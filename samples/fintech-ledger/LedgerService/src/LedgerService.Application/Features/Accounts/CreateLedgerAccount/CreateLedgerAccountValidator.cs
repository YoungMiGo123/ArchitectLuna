using FluentValidation;

namespace LedgerService.Application.Features.Accounts.CreateLedgerAccount;

public sealed class CreateLedgerAccountValidator : AbstractValidator<CreateLedgerAccountCommand>
{
    public CreateLedgerAccountValidator()
    {
        RuleFor(x => x.AccountNumber).NotEmpty();
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
        RuleFor(x => x.Type).NotEmpty().Must(t => t is "Asset" or "Liability" or "Equity" or "Income" or "Expense").WithMessage("Type must be Asset, Liability, Equity, Income or Expense.");
    }
}
