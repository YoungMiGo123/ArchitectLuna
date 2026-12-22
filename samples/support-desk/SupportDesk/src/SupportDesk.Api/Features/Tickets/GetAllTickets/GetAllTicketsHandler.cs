using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.GetAllTickets;

public sealed class GetAllTicketsHandler : IRequestHandler<GetAllTicketsQuery, Result<PagedResult<GetAllTicketsResult>>>
{

    private readonly IDocumentSession session;

    public GetAllTicketsHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<PagedResult<GetAllTicketsResult>>> Handle(GetAllTicketsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await session.Query<Ticket>().CountAsync(cancellationToken);
        var entities = await session.Query<Ticket>().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllTicketsResult(entity.Id, entity.Subject, entity.RequesterEmail, entity.Priority, entity.Status, entity.AssignedAgentId, entity.OpenedAt)).ToList();
        return Result<PagedResult<GetAllTicketsResult>>.Success(new PagedResult<GetAllTicketsResult>(items, page, pageSize, (long)totalCount));
        // </architect:region>
    }
}
