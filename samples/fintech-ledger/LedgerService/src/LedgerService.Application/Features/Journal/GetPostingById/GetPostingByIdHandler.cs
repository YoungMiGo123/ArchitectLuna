
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.GetPostingById;

public static class GetPostingByIdHandler
{
    public static async Task<Result<GetPostingByIdResult>> Handle(GetPostingByIdQuery message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Posting>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetPostingByIdResult>.Failure(Error.NotFound($"Posting '{message.Id}' was not found."));
        }

        return Result<GetPostingByIdResult>.Success(new GetPostingByIdResult(entity.Id, entity.JournalEntryId, entity.AccountId, entity.DebitCents, entity.CreditCents));
        // </architect:region>
    }
}
