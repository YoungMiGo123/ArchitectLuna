using FluentValidation;

namespace LedgerService.Application.Features.Journal.UpdatePosting;

public sealed class UpdatePostingValidator : AbstractValidator<UpdatePostingCommand>
{
    public UpdatePostingValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.JournalEntryId).NotEmpty();
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.DebitCents).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CreditCents).GreaterThanOrEqualTo(0);
    }
}
