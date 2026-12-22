using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.DeleteApprovalRequest;

public sealed record DeleteApprovalRequestCommand(Guid Id) : IRequest<Result<DeleteApprovalRequestResult>>;
