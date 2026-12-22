
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.DeletePosting;

public static class DeletePostingHandler
{
    public static async Task<Result<DeletePostingResult>> Handle(DeletePostingCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Posting>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<DeletePostingResult>.Failure(Error.NotFound($"Posting '{message.Id}' was not found."));
        }

        session.Delete<Posting>(message.Id);
        await session.SaveChangesAsync(cancellationToken);
        return Result<DeletePostingResult>.Success(new DeletePostingResult(message.Id));
        // </architect:region>
    }
}
