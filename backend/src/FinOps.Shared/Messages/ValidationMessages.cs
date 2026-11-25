using System.Globalization;

namespace FinOps.Shared.Messages;

/// <summary>
/// Single source of validation text. Validators compose these; no validator holds literal text.
/// </summary>
public static class ValidationMessages
{
    public const string Required = "{0} is required.";
    public const string MaxLength = "{0} must not exceed {1} characters.";
    public const string GreaterThanZero = "{0} must be greater than zero.";
    public const string NotNegative = "{0} must not be negative.";
    public const string InvalidEmail = "A valid email address is required.";
    public const string InvalidDateRange = "The end date must not be earlier than the start date.";
    public const string PasswordTooWeak ="The password must be at least 8 characters and include an upper case letter, a lower case letter and a digit.";
    public const string UnknownRole = "One or more of the supplied roles does not exist.";
    public const string AtLeastOneRole = "At least one role must be assigned.";
    public const string AccountCodeNumeric = "The account code must be four digits.";
    public const string AccountCodeOutOfRange = "An account code for {0} must be between {1} and {2}.";
    public const string JournalNeedsTwoLines = "A journal requires at least two lines.";
    public const string JournalLineOneSided = "Each journal line must carry either a debit or a credit, not both.";
    public const string DueDateBeforeInvoiceDate = "The due date must not be earlier than the document date.";
    public const string PageSizeTooLarge = "The page size must not exceed {0}.";

    public static string For(string template, params object[] arguments)
    {
        return string.Format(CultureInfo.InvariantCulture, template, arguments);
    }
}
