using System.Net;
using FinOps.Api.IntegrationTests.Fixtures;
using FinOps.Application.Modules.Accounts.Dtos;
using FinOps.Application.Modules.Bills.Dtos;
using FinOps.Application.Modules.Invoices.Dtos;
using FinOps.Application.Modules.Parties.Dtos;
using FinOps.Application.Modules.Payments.Dtos;
using FinOps.Application.Modules.Receipts.Dtos;
using FinOps.Application.Modules.Reports.Dtos;
using FluentAssertions;
using Xunit;

namespace FinOps.Api.IntegrationTests;

/// <summary>
/// The receivables and payables cycles end to end, against the real API and a real database.
/// Every scenario finishes by asserting that the trial balance still balances, which is the
/// single check that proves the ledger was not corrupted.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class ReceivablesPayablesScenarioTests
{
    private readonly ApiFactory _factory;

    public ReceivablesPayablesScenarioTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Invoice_to_cash_settles_the_invoice_and_keeps_the_ledger_balanced()
    {
        var controller = await SignInAsControllerAsync();
        var accounts = await LoadAccountsAsync(controller);
        var bankAccountId = await EnsureBankAccountAsync(controller, accounts["1010"]);
        var customerId = await CreateCustomerAsync(controller);

        var invoice = await CreateInvoiceAsync(controller, customerId, accounts["4000"], 1500m);
        invoice.Status.Should().Be(DocumentStatus.Draft);
        invoice.JournalId.Should().BeNull();

        var issued = await ApiClient.ReadAsync<InvoiceDetailDto>(
            await controller.PostAsync($"/api/v1/invoices/{invoice.Id}/issue", new { rowVersion = invoice.RowVersion }));

        issued.Status.Should().Be(DocumentStatus.Issued);
        issued.JournalId.Should().NotBeNull();
        issued.OutstandingAmount.Should().Be(1500m);

        // Cash arrives and is matched to the invoice in one call.
        var receipt = await ApiClient.ReadAsync<ReceiptDetailDto>(
            await controller.PostAsync("/api/v1/receipts", new
            {
                customerId,
                receiptDate = Today(),
                bankAccountId,
                amount = 1500m,
                allocations = new[] { new { customerInvoiceId = invoice.Id, amount = 1500m } }
            }));

        receipt.UnallocatedAmount.Should().Be(0m);

        var settled = await ApiClient.ReadAsync<InvoiceDetailDto>(
            await controller.GetAsync($"/api/v1/invoices/{invoice.Id}"));

        settled.Status.Should().Be(DocumentStatus.Paid);
        settled.OutstandingAmount.Should().Be(0m);

        await AssertTrialBalanceBalancesAsync(controller);
    }

    [Fact]
    public async Task Over_allocating_a_receipt_is_refused_and_changes_nothing()
    {
        var controller = await SignInAsControllerAsync();
        var accounts = await LoadAccountsAsync(controller);
        var bankAccountId = await EnsureBankAccountAsync(controller, accounts["1010"]);
        var customerId = await CreateCustomerAsync(controller);

        var invoice = await CreateInvoiceAsync(controller, customerId, accounts["4000"], 500m);
        await controller.PostAsync($"/api/v1/invoices/{invoice.Id}/issue", new { rowVersion = invoice.RowVersion });

        var response = await controller.PostAsync("/api/v1/receipts", new
        {
            customerId,
            receiptDate = Today(),
            bankAccountId,
            amount = 1000m,
            allocations = new[] { new { customerInvoiceId = invoice.Id, amount = 900m } }
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var unchanged = await ApiClient.ReadAsync<InvoiceDetailDto>(
            await controller.GetAsync($"/api/v1/invoices/{invoice.Id}"));

        unchanged.AllocatedAmount.Should().Be(0m, "a refused allocation must leave the invoice untouched");
        await AssertTrialBalanceBalancesAsync(controller);
    }

    [Fact]
    public async Task A_payment_requires_a_second_user_to_approve_it()
    {
        var controller = await SignInAsControllerAsync();
        var accountant = await SignInAsAccountantAsync();
        var accounts = await LoadAccountsAsync(controller);
        var bankAccountId = await EnsureBankAccountAsync(controller, accounts["1010"]);
        var vendorId = await CreateVendorAsync(controller);

        var bill = await CreateBillAsync(accountant, vendorId, accounts["6120"], 840.55m);
        var received = await ApiClient.ReadAsync<BillDetailDto>(
            await accountant.PostAsync($"/api/v1/bills/{bill.Id}/receive", new { rowVersion = bill.RowVersion }));

        received.Status.Should().Be(DocumentStatus.Issued);

        var payment = await ApiClient.ReadAsync<PaymentDetailDto>(
            await accountant.PostAsync("/api/v1/payments", new
            {
                vendorId,
                paymentDate = Today(),
                bankAccountId,
                allocations = new[] { new { vendorBillId = bill.Id, amount = 840.55m } }
            }));

        payment.Amount.Should().Be(840.55m);

        var submitted = await ApiClient.ReadAsync<PaymentDetailDto>(
            await accountant.PostAsync($"/api/v1/payments/{payment.Id}/submit", new { rowVersion = payment.RowVersion }));

        // The accountant lacks the Controller role entirely.
        (await accountant.PostAsync($"/api/v1/payments/{payment.Id}/approve", new { rowVersion = submitted.RowVersion }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var approved = await ApiClient.ReadAsync<PaymentDetailDto>(
            await controller.PostAsync($"/api/v1/payments/{payment.Id}/approve", new { rowVersion = submitted.RowVersion }));

        var posted = await ApiClient.ReadAsync<PaymentDetailDto>(
            await controller.PostAsync($"/api/v1/payments/{payment.Id}/post", new { rowVersion = approved.RowVersion }));

        posted.Status.Should().Be(PaymentStatus.Posted);
        posted.JournalId.Should().NotBeNull();

        var settledBill = await ApiClient.ReadAsync<BillDetailDto>(
            await controller.GetAsync($"/api/v1/bills/{bill.Id}"));

        settledBill.Status.Should().Be(DocumentStatus.Paid);
        settledBill.OutstandingAmount.Should().Be(0m);

        await AssertTrialBalanceBalancesAsync(controller);
    }

    [Fact]
    public async Task A_controller_cannot_approve_a_payment_they_submitted_themselves()
    {
        var controller = await SignInAsControllerAsync();
        var accounts = await LoadAccountsAsync(controller);
        var bankAccountId = await EnsureBankAccountAsync(controller, accounts["1010"]);
        var vendorId = await CreateVendorAsync(controller);

        var bill = await CreateBillAsync(controller, vendorId, accounts["6120"], 100m);
        await controller.PostAsync($"/api/v1/bills/{bill.Id}/receive", new { rowVersion = bill.RowVersion });

        var payment = await ApiClient.ReadAsync<PaymentDetailDto>(
            await controller.PostAsync("/api/v1/payments", new
            {
                vendorId,
                paymentDate = Today(),
                bankAccountId,
                allocations = new[] { new { vendorBillId = bill.Id, amount = 100m } }
            }));

        var submitted = await ApiClient.ReadAsync<PaymentDetailDto>(
            await controller.PostAsync($"/api/v1/payments/{payment.Id}/submit", new { rowVersion = payment.RowVersion }));

        var response = await controller.PostAsync(
            $"/api/v1/payments/{payment.Id}/approve",
            new { rowVersion = submitted.RowVersion });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // The queue must not offer an item the server would refuse.
        var queue = await ApiClient.ReadAsync<List<PendingPaymentDto>>(
            await controller.GetAsync("/api/v1/payments/pending"));

        queue.Should().NotContain(item => item.Id == payment.Id);
    }

    [Fact]
    public async Task Bank_movements_and_a_transfer_keep_the_ledger_balanced()
    {
        var controller = await SignInAsControllerAsync();
        var accounts = await LoadAccountsAsync(controller);
        var operating = await EnsureBankAccountAsync(controller, accounts["1010"]);

        var savings = await ApiClient.ReadAsync<Application.Modules.Banking.Dtos.BankAccountDto>(
            await controller.PostAsync("/api/v1/bank-accounts", new
            {
                accountName = $"Savings {Guid.NewGuid():N}"[..20],
                accountNumber = $"SV{Guid.NewGuid():N}"[..12],
                bankName = "Contoso Bank",
                ledgerAccountId = accounts["1400"]
            }));

        await controller.PostAsync("/api/v1/bank-transactions", new
        {
            bankAccountId = operating,
            transactionDate = Today(),
            transactionType = 1,
            amount = 5000m,
            description = "Capital injection",
            counterAccountId = accounts["3000"]
        });

        await controller.PostAsync("/api/v1/bank-transactions/transfer", new
        {
            fromBankAccountId = operating,
            toBankAccountId = savings.Id,
            transactionDate = Today(),
            amount = 1200m,
            description = "Sweep to savings"
        });

        await AssertTrialBalanceBalancesAsync(controller);
    }

    private async Task AssertTrialBalanceBalancesAsync(ApiClient client)
    {
        var trialBalance = await ApiClient.ReadAsync<TrialBalanceDto>(
            await client.GetAsync("/api/v1/reports/trial-balance"));

        trialBalance.IsBalanced.Should().BeTrue();
        trialBalance.TotalDebit.Should().Be(trialBalance.TotalCredit);
    }

    private async Task<ApiClient> SignInAsControllerAsync()
    {
        return await new ApiClient(_factory.CreateClient())
            .SignInAsync(TestUsers.AdminEmail, TestUsers.AdminPassword);
    }

    private async Task<ApiClient> SignInAsAccountantAsync()
    {
        var controller = await SignInAsControllerAsync();

        var response = await controller.PostAsync("/api/v1/users", new
        {
            email = TestUsers.AccountantEmail,
            fullName = TestUsers.AccountantName,
            password = TestUsers.AccountantPassword,
            roles = new[] { ApplicationRoles.Accountant }
        });

        if (response.StatusCode != HttpStatusCode.Conflict)
        {
            response.IsSuccessStatusCode.Should().BeTrue();
        }

        return await new ApiClient(_factory.CreateClient())
            .SignInAsync(TestUsers.AccountantEmail, TestUsers.AccountantPassword);
    }

    private static async Task<Dictionary<string, int>> LoadAccountsAsync(ApiClient client)
    {
        var accounts = await ApiClient.ReadAsync<PagedResult<AccountListItemDto>>(
            await client.GetAsync("/api/v1/accounts?pageSize=100"));

        return accounts.Items.ToDictionary(account => account.AccountCode, account => account.Id, StringComparer.Ordinal);
    }

    private static async Task<int> EnsureBankAccountAsync(ApiClient client, int ledgerAccountId)
    {
        var existing = await ApiClient.ReadAsync<PagedResult<Application.Modules.Banking.Dtos.BankAccountListItemDto>>(
            await client.GetAsync("/api/v1/bank-accounts?pageSize=10"));

        if (existing.Items.Count > 0)
        {
            return existing.Items[0].Id;
        }

        var created = await ApiClient.ReadAsync<Application.Modules.Banking.Dtos.BankAccountDto>(
            await client.PostAsync("/api/v1/bank-accounts", new
            {
                accountName = "Operating Account",
                accountNumber = "OP-0001",
                bankName = "Contoso Bank",
                ledgerAccountId
            }));

        return created.Id;
    }

    private static async Task<int> CreateCustomerAsync(ApiClient client)
    {
        var created = await ApiClient.ReadAsync<CustomerDto>(
            await client.PostAsync("/api/v1/customers", new
            {
                customerCode = $"C{Guid.NewGuid():N}"[..8],
                name = "Integration Customer",
                paymentTermDays = 30,
                contact = new { email = "it@customer.test" }
            }));

        return created.Id;
    }

    private static async Task<int> CreateVendorAsync(ApiClient client)
    {
        var created = await ApiClient.ReadAsync<VendorDto>(
            await client.PostAsync("/api/v1/vendors", new
            {
                vendorCode = $"V{Guid.NewGuid():N}"[..8],
                name = "Integration Vendor",
                paymentTermDays = 15,
                contact = new { email = "it@vendor.test" }
            }));

        return created.Id;
    }

    private static async Task<InvoiceDetailDto> CreateInvoiceAsync(
        ApiClient client,
        int customerId,
        int revenueAccountId,
        decimal amount)
    {
        var response = await client.PostAsync("/api/v1/invoices", new
        {
            customerId,
            documentDate = Today(),
            dueDate = TodayPlus(30),
            description = "Integration invoice",
            lines = new[]
            {
                new { accountId = revenueAccountId, description = "Services", quantity = 1m, unitPrice = amount }
            }
        });

        response.IsSuccessStatusCode.Should().BeTrue();

        return await ApiClient.ReadAsync<InvoiceDetailDto>(response);
    }

    private static async Task<BillDetailDto> CreateBillAsync(
        ApiClient client,
        int vendorId,
        int expenseAccountId,
        decimal amount)
    {
        var response = await client.PostAsync("/api/v1/bills", new
        {
            vendorId,
            documentDate = Today(),
            dueDate = TodayPlus(15),
            description = "Integration bill",
            lines = new[]
            {
                new { accountId = expenseAccountId, description = "Hosting", quantity = 1m, unitPrice = amount }
            }
        });

        response.IsSuccessStatusCode.Should().BeTrue();

        return await ApiClient.ReadAsync<BillDetailDto>(response);
    }

    private static string Today()
    {
        return DateOnly.FromDateTime(DateTime.UtcNow).ToIsoDate();
    }

    private static string TodayPlus(int days)
    {
        return DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days).ToIsoDate();
    }
}
