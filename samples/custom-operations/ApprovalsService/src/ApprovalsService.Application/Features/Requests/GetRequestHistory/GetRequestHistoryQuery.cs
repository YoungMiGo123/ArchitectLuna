using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.GetRequestHistory;

public sealed record GetRequestHistoryQuery(Guid Id) : IRequest<Result<GetRequestHistoryResult>>;
