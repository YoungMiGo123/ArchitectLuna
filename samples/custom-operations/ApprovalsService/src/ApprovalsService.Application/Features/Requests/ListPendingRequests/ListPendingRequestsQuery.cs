using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.ListPendingRequests;

public sealed record ListPendingRequestsQuery(Guid? RequestedBy) : IRequest<Result<ListPendingRequestsResult>>;
