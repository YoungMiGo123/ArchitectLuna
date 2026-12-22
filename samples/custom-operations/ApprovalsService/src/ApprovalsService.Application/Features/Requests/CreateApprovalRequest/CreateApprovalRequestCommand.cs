using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.CreateApprovalRequest;

public sealed record CreateApprovalRequestCommand(string Title, Guid RequestedBy, long AmountCents, string Status) : IRequest<Result<CreateApprovalRequestResult>>;
