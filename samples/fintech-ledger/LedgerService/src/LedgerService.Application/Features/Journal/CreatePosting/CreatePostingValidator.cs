using FluentValidation;

namespace LedgerService.Application.Features.Journal.CreatePosting;

public sealed class CreatePostingValidator : AbstractValidator<CreatePostingCommand>
{
    public CreatePostingValidator()
    {
        RuleFor(x => x.JournalEntryId).NotEmpty();
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.DebitCents).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CreditCents).GreaterThanOrEqualTo(0);
    }
}
