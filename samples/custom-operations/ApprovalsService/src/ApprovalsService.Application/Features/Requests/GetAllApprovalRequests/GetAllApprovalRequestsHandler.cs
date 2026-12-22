using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Persistence;
using ApprovalsService.Domain.Entities;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.GetAllApprovalRequests;

public sealed class GetAllApprovalRequestsHandler : IRequestHandler<GetAllApprovalRequestsQuery, Result<PagedResult<GetAllApprovalRequestsResult>>>
{

    private readonly IInMemoryStore store;

    public GetAllApprovalRequestsHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllApprovalRequestsResult>>> Handle(GetAllApprovalRequestsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<ApprovalRequest>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllApprovalRequestsResult(entity.Id, entity.Title, entity.RequestedBy, entity.AmountCents, entity.Status)).ToList();
        return Result<PagedResult<GetAllApprovalRequestsResult>>.Success(new PagedResult<GetAllApprovalRequestsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
