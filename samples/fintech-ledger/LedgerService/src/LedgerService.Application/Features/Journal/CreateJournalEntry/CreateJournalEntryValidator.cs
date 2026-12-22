using FluentValidation;

namespace LedgerService.Application.Features.Journal.CreateJournalEntry;

public sealed class CreateJournalEntryValidator : AbstractValidator<CreateJournalEntryCommand>
{
    public CreateJournalEntryValidator()
    {
        RuleFor(x => x.Reference).NotEmpty();
    }
}
