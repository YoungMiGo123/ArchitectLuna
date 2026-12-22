using FluentValidation;

namespace LedgerService.Application.Features.Accounts.CloseAccount;

public sealed class CloseAccountValidator : AbstractValidator<CloseAccountCommand>
{
    public CloseAccountValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ClosedBy).NotEmpty();
    }
}
