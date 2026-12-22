using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.GetAllApprovalRequests;

public sealed record GetAllApprovalRequestsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllApprovalRequestsResult>>>;
