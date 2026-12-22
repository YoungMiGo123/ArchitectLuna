using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Agents.GetAllAgents;

public sealed class GetAllAgentsHandler : IRequestHandler<GetAllAgentsQuery, Result<PagedResult<GetAllAgentsResult>>>
{

    private readonly IDocumentSession session;

    public GetAllAgentsHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<PagedResult<GetAllAgentsResult>>> Handle(GetAllAgentsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await session.Query<Agent>().CountAsync(cancellationToken);
        var entities = await session.Query<Agent>().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllAgentsResult(entity.Id, entity.DisplayName, entity.Email, entity.IsOnline)).ToList();
        return Result<PagedResult<GetAllAgentsResult>>.Success(new PagedResult<GetAllAgentsResult>(items, page, pageSize, (long)totalCount));
        // </architect:region>
    }
}
