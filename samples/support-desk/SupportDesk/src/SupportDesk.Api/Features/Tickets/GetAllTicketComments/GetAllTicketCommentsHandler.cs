using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.GetAllTicketComments;

public sealed class GetAllTicketCommentsHandler : IRequestHandler<GetAllTicketCommentsQuery, Result<PagedResult<GetAllTicketCommentsResult>>>
{

    private readonly IDocumentSession session;

    public GetAllTicketCommentsHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<PagedResult<GetAllTicketCommentsResult>>> Handle(GetAllTicketCommentsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await session.Query<TicketComment>().CountAsync(cancellationToken);
        var entities = await session.Query<TicketComment>().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllTicketCommentsResult(entity.Id, entity.TicketId, entity.AuthorId, entity.Body, entity.IsInternal)).ToList();
        return Result<PagedResult<GetAllTicketCommentsResult>>.Success(new PagedResult<GetAllTicketCommentsResult>(items, page, pageSize, (long)totalCount));
        // </architect:region>
    }
}
