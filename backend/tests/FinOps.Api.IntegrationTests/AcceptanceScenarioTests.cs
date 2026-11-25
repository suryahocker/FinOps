using System.Net;
using System.Net.Http.Json;
using FinOps.Api.IntegrationTests.Fixtures;
using FinOps.Application.Modules.Accounts.Dtos;
using FinOps.Application.Modules.Fiscal.Dtos;
using FinOps.Application.Modules.Journals.Dtos;
using FinOps.Application.Modules.Reports.Dtos;
using FinOps.Application.Modules.Users.Dtos;
using FluentAssertions;
using Xunit;

namespace FinOps.Api.IntegrationTests;

/// <summary>
/// The nine acceptance scenarios from BRD section 15.3, executed against the real API and a real
/// SQL Server database. If one of these fails, the accounting engine is not safe to use.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class AcceptanceScenarioTests
{
    private readonly ApiFactory _factory;

    public AcceptanceScenarioTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Unbalanced_journal_submitted_is_rejected_with_the_mismatch_reported()
    {
        var controller = await SignInAsControllerAsync();
        var (debitAccount, creditAccount) = await ResolveAccountPairAsync(controller);

        var response = await controller.PostAsync("/api/v1/journals", new
        {
            journalDate = Today(),
            description = "Unbalanced entry",
            lines = new[]
            {
                new { accountId = debitAccount, debit = 100m, credit = 0m },
                new { accountId = creditAccount, debit = 0m, credit = 90m }
            }
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var error = await ApiClient.ReadErrorAsync(response);
        error.Code.Should().Be(ErrorCodes.Validation);
    }

    [Fact]
    public async Task Creator_attempting_to_approve_their_own_journal_is_denied()
    {
        var controller = await SignInAsControllerAsync();
        var journal = await CreateSubmittedJournalAsync(controller);

        var response = await controller.PostAsync(
            $"/api/v1/journals/{journal.Id}/approve",
            new { rowVersion = journal.RowVersion });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // The refused attempt itself must be auditable.
        var audit = await ApiClient.ReadAsync<List<JournalAuditEntryDto>>(
            await controller.GetAsync($"/api/v1/journals/{journal.Id}/audit"));

        audit.Should().Contain(entry => entry.Action == AuditAction.SelfApprovalBlocked);
    }

    [Fact]
    public async Task Journal_posted_into_a_closed_period_is_rejected()
    {
        var controller = await SignInAsControllerAsync();
        var period = await ApiClient.ReadAsync<FiscalPeriodDto>(
            await controller.GetAsync("/api/v1/periods/current"));

        var closeResponse = await controller.PostAsync($"/api/v1/periods/{period.Id}/close");
        closeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        try
        {
            var (debitAccount, creditAccount) = await ResolveAccountPairAsync(controller);
            var response = await controller.PostAsync("/api/v1/journals", new
            {
                journalDate = Today(),
                description = "Into a closed period",
                lines = new[]
                {
                    new { accountId = debitAccount, debit = 50m, credit = 0m },
                    new { accountId = creditAccount, debit = 0m, credit = 50m }
                }
            });

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var error = await ApiClient.ReadErrorAsync(response);
            error.Title.Should().Contain("closed");
        }
        finally
        {
            await controller.PostAsync(
                $"/api/v1/periods/{period.Id}/reopen",
                new { reason = "Integration test cleanup" });
        }
    }

    [Fact]
    public async Task Posted_journal_cannot_be_modified_and_must_be_corrected_by_reversal()
    {
        var controller = await SignInAsControllerAsync();
        var accountant = await SignInAsAccountantAsync();

        var submitted = await CreateSubmittedJournalAsync(accountant);
        var approved = await ApiClient.ReadAsync<JournalDetailDto>(
            await controller.PostAsync(
                $"/api/v1/journals/{submitted.Id}/approve",
                new { rowVersion = submitted.RowVersion }));

        var posted = await ApiClient.ReadAsync<JournalDetailDto>(
            await controller.PostAsync(
                $"/api/v1/journals/{approved.Id}/post",
                new { rowVersion = approved.RowVersion }));

        posted.Status.Should().Be(JournalStatus.Posted);

        var edit = await accountant.PutAsync($"/api/v1/journals/{posted.Id}", new
        {
            journalDate = Today(),
            description = "Attempted edit after posting",
            rowVersion = posted.RowVersion,
            lines = posted.Lines.Select(line => new
            {
                accountId = line.AccountId,
                debit = line.Debit,
                credit = line.Credit
            })
        });

        edit.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var reversal = await ApiClient.ReadAsync<JournalDetailDto>(
            await controller.PostAsync($"/api/v1/journals/{posted.Id}/reverse", new
            {
                reversalDate = Today(),
                reason = "Correcting an incorrect accrual",
                rowVersion = posted.RowVersion
            }));

        reversal.ReversalOfJournalId.Should().Be(posted.Id);
        reversal.TotalDebit.Should().Be(posted.TotalCredit);
    }

    [Fact]
    public async Task Trial_balance_debits_always_equal_credits()
    {
        var controller = await SignInAsControllerAsync();
        var accountant = await SignInAsAccountantAsync();

        var submitted = await CreateSubmittedJournalAsync(accountant);
        var approved = await ApiClient.ReadAsync<JournalDetailDto>(
            await controller.PostAsync(
                $"/api/v1/journals/{submitted.Id}/approve",
                new { rowVersion = submitted.RowVersion }));

        await controller.PostAsync(
            $"/api/v1/journals/{approved.Id}/post",
            new { rowVersion = approved.RowVersion });

        var trialBalance = await ApiClient.ReadAsync<TrialBalanceDto>(
            await controller.GetAsync("/api/v1/reports/trial-balance"));

        trialBalance.IsBalanced.Should().BeTrue();
        trialBalance.TotalDebit.Should().Be(trialBalance.TotalCredit);
    }

    [Fact]
    public async Task Deactivated_user_is_denied_access()
    {
        var controller = await SignInAsControllerAsync();
        await EnsureAccountantExistsAsync(controller);

        var users = await ApiClient.ReadAsync<PagedResult<UserDto>>(
            await controller.GetAsync($"/api/v1/users?search={TestUsers.AccountantEmail}"));

        var accountant = users.Items.Single(user => user.Email == TestUsers.AccountantEmail);
        await controller.PostAsync($"/api/v1/users/{accountant.Id}/deactivate");

        try
        {
            var client = new ApiClient(_factory.CreateClient());
            var signIn = async () => await client.SignInAsync(
                TestUsers.AccountantEmail,
                TestUsers.AccountantPassword);

            await signIn.Should().ThrowAsync<HttpRequestException>();
        }
        finally
        {
            await controller.PostAsync($"/api/v1/users/{accountant.Id}/activate");
        }
    }

    [Fact]
    public async Task Unauthorized_user_cannot_reach_another_role_s_endpoints()
    {
        var accountant = await SignInAsAccountantAsync();

        var createUser = await accountant.PostAsync("/api/v1/users", new
        {
            email = "should-not-exist@finops.local",
            fullName = "Nope",
            password = "Passw0rd#1",
            roles = new[] { ApplicationRoles.Viewer }
        });

        createUser.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var closePeriod = await accountant.PostAsync("/api/v1/periods/1/close");
        closePeriod.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Anonymous_requests_to_protected_endpoints_are_refused()
    {
        var client = new ApiClient(_factory.CreateClient());

        var response = await client.GetAsync("/api/v1/accounts");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_stale_edit_is_refused_with_a_concurrency_conflict()
    {
        var accountant = await SignInAsAccountantAsync();
        var draft = await CreateDraftAsync(accountant);

        var body = new
        {
            journalDate = Today(),
            description = "First edit",
            rowVersion = draft.RowVersion,
            lines = draft.Lines.Select(line => new
            {
                accountId = line.AccountId,
                debit = line.Debit,
                credit = line.Credit
            })
        };

        (await accountant.PutAsync($"/api/v1/journals/{draft.Id}", body))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        // The same row version is now stale.
        var second = await accountant.PutAsync($"/api/v1/journals/{draft.Id}", body);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ApiClient.ReadErrorAsync(second)).Code.Should().Be(ErrorCodes.Conflict);
    }

    private async Task<ApiClient> SignInAsControllerAsync()
    {
        return await new ApiClient(_factory.CreateClient())
            .SignInAsync(TestUsers.AdminEmail, TestUsers.AdminPassword);
    }

    private async Task<ApiClient> SignInAsAccountantAsync()
    {
        var controller = await SignInAsControllerAsync();
        await EnsureAccountantExistsAsync(controller);

        return await new ApiClient(_factory.CreateClient())
            .SignInAsync(TestUsers.AccountantEmail, TestUsers.AccountantPassword);
    }

    private static async Task EnsureAccountantExistsAsync(ApiClient controller)
    {
        var response = await controller.PostAsync("/api/v1/users", new
        {
            email = TestUsers.AccountantEmail,
            fullName = TestUsers.AccountantName,
            password = TestUsers.AccountantPassword,
            roles = new[] { ApplicationRoles.Accountant }
        });

        // Already created by an earlier test in the run.
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            return;
        }

        response.IsSuccessStatusCode.Should().BeTrue();
    }

    private static async Task<(int DebitAccount, int CreditAccount)> ResolveAccountPairAsync(ApiClient client)
    {
        var accounts = await ApiClient.ReadAsync<PagedResult<AccountListItemDto>>(
            await client.GetAsync("/api/v1/accounts?pageSize=50"));

        var expense = accounts.Items.First(account => account.AccountCode == "6120");
        var liability = accounts.Items.First(account => account.AccountCode == "2100");

        return (expense.Id, liability.Id);
    }

    private static async Task<JournalDetailDto> CreateDraftAsync(ApiClient client)
    {
        var (debitAccount, creditAccount) = await ResolveAccountPairAsync(client);

        var response = await client.PostAsync("/api/v1/journals", new
        {
            journalDate = Today(),
            description = "Integration test accrual",
            reference = "IT-1",
            lines = new[]
            {
                new { accountId = debitAccount, debit = 1234.56m, credit = 0m },
                new { accountId = creditAccount, debit = 0m, credit = 1234.56m }
            }
        });

        response.IsSuccessStatusCode.Should().BeTrue();

        return await ApiClient.ReadAsync<JournalDetailDto>(response);
    }

    private static async Task<JournalDetailDto> CreateSubmittedJournalAsync(ApiClient client)
    {
        var draft = await CreateDraftAsync(client);

        var response = await client.PostAsync(
            $"/api/v1/journals/{draft.Id}/submit",
            new { rowVersion = draft.RowVersion });

        response.IsSuccessStatusCode.Should().BeTrue();

        return await ApiClient.ReadAsync<JournalDetailDto>(response);
    }

    private static string Today()
    {
        return DateOnly.FromDateTime(DateTime.UtcNow).ToIsoDate();
    }
}
