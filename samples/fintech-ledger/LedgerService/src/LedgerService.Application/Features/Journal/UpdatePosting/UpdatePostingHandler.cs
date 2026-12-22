
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.UpdatePosting;

public static class UpdatePostingHandler
{
    public static async Task<Result<UpdatePostingResult>> Handle(UpdatePostingCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Posting>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<UpdatePostingResult>.Failure(Error.NotFound($"Posting '{message.Id}' was not found."));
        }

        entity.JournalEntryId = message.JournalEntryId;
        entity.AccountId = message.AccountId;
        entity.DebitCents = message.DebitCents;
        entity.CreditCents = message.CreditCents;
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<UpdatePostingResult>.Success(new UpdatePostingResult(entity.Id));
        // </architect:region>
    }
}
