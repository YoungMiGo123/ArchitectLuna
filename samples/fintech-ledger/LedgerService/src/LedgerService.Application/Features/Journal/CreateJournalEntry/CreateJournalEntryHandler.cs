
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.CreateJournalEntry;

public static class CreateJournalEntryHandler
{
    public static async Task<Result<CreateJournalEntryResult>> Handle(CreateJournalEntryCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new JournalEntry
        {
            Id = Guid.NewGuid(),
            Reference = message.Reference,
            BookedAt = message.BookedAt,
            Description = message.Description,
        };
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<CreateJournalEntryResult>.Success(new CreateJournalEntryResult(entity.Id));
        // </architect:region>
    }
}
