
using LedgerService.Application.Common.Results;

using LedgerService.Domain.Documents;

using Marten;


namespace LedgerService.Application.Features.Journal.GetAllJournalEntries;

public static class GetAllJournalEntriesHandler
{
    public static async Task<Result<PagedResult<GetAllJournalEntriesResult>>> Handle(GetAllJournalEntriesQuery message, IDocumentSession session, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await session.Query<JournalEntry>().CountAsync(cancellationToken);
        var entities = await session.Query<JournalEntry>().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllJournalEntriesResult(entity.Id, entity.Reference, entity.BookedAt, entity.Description)).ToList();
        return Result<PagedResult<GetAllJournalEntriesResult>>.Success(new PagedResult<GetAllJournalEntriesResult>(items, page, pageSize, (long)totalCount));
        // </architect:region>
    }
}
