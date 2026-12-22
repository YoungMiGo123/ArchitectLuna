using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.UpdateApprovalRequest;

public sealed record UpdateApprovalRequestCommand(Guid Id, string Title, Guid RequestedBy, long AmountCents, string Status) : IRequest<Result<UpdateApprovalRequestResult>>;
