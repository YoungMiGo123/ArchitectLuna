
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.CreatePosting;

public static class CreatePostingHandler
{
    public static async Task<Result<CreatePostingResult>> Handle(CreatePostingCommand message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Posting
        {
            Id = Guid.NewGuid(),
            JournalEntryId = message.JournalEntryId,
            AccountId = message.AccountId,
            DebitCents = message.DebitCents,
            CreditCents = message.CreditCents,
        };
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<CreatePostingResult>.Success(new CreatePostingResult(entity.Id));
        // </architect:region>
    }
}
