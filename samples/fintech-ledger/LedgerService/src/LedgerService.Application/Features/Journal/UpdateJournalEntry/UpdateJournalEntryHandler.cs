
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.UpdateJournalEntry;

public static class UpdateJournalEntryHandler
{
    public static async Task<Result<UpdateJournalEntryResult>> Handle(UpdateJournalEntryCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<JournalEntry>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateJournalEntryResult>.Failure(Error.NotFound($"JournalEntry '{message.Id}' was not found."));
        }

        entity.Reference = message.Reference;
        entity.BookedAt = message.BookedAt;
        entity.Description = message.Description;
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<UpdateJournalEntryResult>.Success(new UpdateJournalEntryResult(entity.Id));
        // </architect:region>
    }
}
