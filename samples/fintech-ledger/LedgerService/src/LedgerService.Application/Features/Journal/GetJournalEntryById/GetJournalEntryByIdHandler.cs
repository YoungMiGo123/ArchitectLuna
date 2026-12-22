
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.GetJournalEntryById;

public static class GetJournalEntryByIdHandler
{
    public static async Task<Result<GetJournalEntryByIdResult>> Handle(GetJournalEntryByIdQuery message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<JournalEntry>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetJournalEntryByIdResult>.Failure(Error.NotFound($"JournalEntry '{message.Id}' was not found."));
        }

        return Result<GetJournalEntryByIdResult>.Success(new GetJournalEntryByIdResult(entity.Id, entity.Reference, entity.BookedAt, entity.Description));
        // </architect:region>
    }
}
