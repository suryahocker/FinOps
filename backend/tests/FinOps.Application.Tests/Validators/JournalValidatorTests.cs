using FinOps.Application.Modules.Journals.Dtos;
using FinOps.Application.Modules.Journals.Validators;
using FluentAssertions;
using Xunit;

namespace FinOps.Application.Tests.Validators;

/// <summary>
/// The request validators give the client a field-level message before the aggregate is reached.
/// The aggregate remains the authority; these tests prove the two agree.
/// </summary>
public sealed class JournalValidatorTests
{
    private readonly SaveJournalRequestValidator _validator = new();

    [Fact]
    public void A_balanced_two_line_journal_passes()
    {
        var result = _validator.Validate(BuildRequest(100m, 100m));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void An_unbalanced_journal_fails_on_the_lines_property()
    {
        var result = _validator.Validate(BuildRequest(100m, 90m));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(failure => failure.PropertyName == "lines");
    }

    [Fact]
    public void A_journal_with_fewer_than_two_lines_fails()
    {
        var request = new SaveJournalRequest
        {
            JournalDate = new DateOnly(2026, 3, 15),
            Description = "One line only",
            Lines = new List<SaveJournalLineRequest>
            {
                new() { AccountId = 1, Debit = 100m }
            }
        };

        var result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void A_missing_description_fails()
    {
        var request = BuildRequest(100m, 100m);
        request.Description = string.Empty;

        var result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(failure => failure.PropertyName == nameof(SaveJournalRequest.Description));
    }

    [Fact]
    public void A_line_with_both_a_debit_and_a_credit_fails()
    {
        var request = BuildRequest(100m, 100m);
        request.Lines[0].Credit = 100m;

        var result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void A_negative_amount_fails()
    {
        var request = BuildRequest(-100m, -100m);

        var result = _validator.Validate(request);

        result.IsValid.Should().BeFalse();
    }

    private static SaveJournalRequest BuildRequest(decimal debit, decimal credit)
    {
        return new SaveJournalRequest
        {
            JournalDate = new DateOnly(2026, 3, 15),
            Description = "Test journal",
            Lines = new List<SaveJournalLineRequest>
            {
                new() { AccountId = 1, Debit = debit, Credit = 0m },
                new() { AccountId = 2, Debit = 0m, Credit = credit }
            }
        };
    }
}
