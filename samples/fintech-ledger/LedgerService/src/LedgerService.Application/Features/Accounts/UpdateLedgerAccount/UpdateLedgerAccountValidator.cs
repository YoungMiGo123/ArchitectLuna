using FluentValidation;

namespace LedgerService.Application.Features.Accounts.UpdateLedgerAccount;

public sealed class UpdateLedgerAccountValidator : AbstractValidator<UpdateLedgerAccountCommand>
{
    public UpdateLedgerAccountValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.AccountNumber).NotEmpty();
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(3);
        RuleFor(x => x.Type).NotEmpty().Must(t => t is "Asset" or "Liability" or "Equity" or "Income" or "Expense").WithMessage("Type must be Asset, Liability, Equity, Income or Expense.");
    }
}
