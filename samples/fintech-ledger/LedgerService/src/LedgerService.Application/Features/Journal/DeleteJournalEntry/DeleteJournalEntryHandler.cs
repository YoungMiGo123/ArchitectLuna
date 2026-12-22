
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.DeleteJournalEntry;

public static class DeleteJournalEntryHandler
{
    public static async Task<Result<DeleteJournalEntryResult>> Handle(DeleteJournalEntryCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<JournalEntry>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteJournalEntryResult>.Failure(Error.NotFound($"JournalEntry '{message.Id}' was not found."));
        }

        session.Delete<JournalEntry>(message.Id);
        await session.SaveChangesAsync(cancellationToken);
        return Result<DeleteJournalEntryResult>.Success(new DeleteJournalEntryResult(message.Id));
        // </architect:region>
    }
}
