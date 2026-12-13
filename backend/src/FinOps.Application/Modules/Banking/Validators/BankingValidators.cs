using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Banking.Dtos;

namespace FinOps.Application.Modules.Banking.Validators;

public sealed class SaveBankAccountRequestValidator : AbstractValidator<SaveBankAccountRequest>
{
    public SaveBankAccountRequestValidator()
    {
        RuleFor(request => request.AccountName).RequiredText("Account name", FieldLengths.Name);
        RuleFor(request => request.AccountNumber).RequiredText("Account number", FieldLengths.BankAccountNumber);
        RuleFor(request => request.BankName).RequiredText("Bank name", FieldLengths.Name);
        RuleFor(request => request.LedgerAccountId).GreaterThan(0);
    }
}

public sealed class RecordBankMovementRequestValidator : AbstractValidator<RecordBankMovementRequest>
{
    public RecordBankMovementRequestValidator()
    {
        RuleFor(request => request.BankAccountId).GreaterThan(0);
        RuleFor(request => request.CounterAccountId).GreaterThan(0);
        RuleFor(request => request.TransactionDate).NotEqual(default(DateOnly));
        RuleFor(request => request.Amount).MoneyGreaterThanZero("Amount");
        RuleFor(request => request.Description).RequiredText("Description", FieldLengths.Description);
        RuleFor(request => request.Reference).OptionalText("Reference", FieldLengths.Reference);

        // Transfers go through their own endpoint, because they need a destination account.
        RuleFor(request => request.TransactionType)
            .Must(type => type == BankTransactionType.Deposit || type == BankTransactionType.Withdrawal)
            .WithMessage("Use the transfer endpoint to move cash between two bank accounts.");
    }
}

public sealed class RecordBankTransferRequestValidator : AbstractValidator<RecordBankTransferRequest>
{
    public RecordBankTransferRequestValidator()
    {
        RuleFor(request => request.FromBankAccountId).GreaterThan(0);
        RuleFor(request => request.ToBankAccountId).GreaterThan(0);
        RuleFor(request => request.TransactionDate).NotEqual(default(DateOnly));
        RuleFor(request => request.Amount).MoneyGreaterThanZero("Amount");
        RuleFor(request => request.Description).RequiredText("Description", FieldLengths.Description);
        RuleFor(request => request.Reference).OptionalText("Reference", FieldLengths.Reference);

        RuleFor(request => request)
            .Must(request => request.FromBankAccountId != request.ToBankAccountId)
            .OverridePropertyName("toBankAccountId")
            .WithMessage(ErrorMessages.TransferNeedsTwoAccounts);
    }
}

public sealed class BankAccountListQueryValidator : PagedQueryValidator<BankAccountListQuery>
{
    public BankAccountListQueryValidator()
    {
        RuleFor(query => query.Search).OptionalText("Search", FieldLengths.Name);
    }
}

public sealed class BankTransactionListQueryValidator : PagedQueryValidator<BankTransactionListQuery>
{
    public BankTransactionListQueryValidator()
    {
        RuleFor(query => query)
            .Must(query => !query.FromDate.HasValue || !query.ToDate.HasValue || query.ToDate >= query.FromDate)
            .OverridePropertyName("toDate")
            .WithMessage(ValidationMessages.InvalidDateRange);
    }
}
