using ApprovalsService.Application.Common.Results;
using Mediator;

namespace ApprovalsService.Application.Features.Requests.RejectRequest;

public sealed record RejectRequestCommand(Guid Id, Guid RejectedBy, string Reason) : IRequest<Result<RejectRequestResult>>;
