using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.GetApprovalRequestById;

public sealed record GetApprovalRequestByIdQuery(Guid Id) : IRequest<Result<GetApprovalRequestByIdResult>>;
