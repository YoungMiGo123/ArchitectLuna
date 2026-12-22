using FluentValidation;

namespace LedgerService.Application.Features.Journal.UpdateJournalEntry;

public sealed class UpdateJournalEntryValidator : AbstractValidator<UpdateJournalEntryCommand>
{
    public UpdateJournalEntryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Reference).NotEmpty();
    }
}
