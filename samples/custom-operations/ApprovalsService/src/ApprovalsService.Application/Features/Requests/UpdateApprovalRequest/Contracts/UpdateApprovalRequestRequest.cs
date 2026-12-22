namespace ApprovalsService.Application.Features.Requests.UpdateApprovalRequest.Contracts;

public sealed record UpdateApprovalRequestRequest(string Title, Guid RequestedBy, long AmountCents, string Status);
