namespace ApprovalsService.Application.Features.Requests.RejectRequest.Contracts;

public sealed record RejectRequestRequest(Guid RejectedBy, string Reason);
