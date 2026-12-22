namespace ApprovalsService.Application.Features.Requests.CreateApprovalRequest.Contracts;

public sealed record CreateApprovalRequestRequest(string Title, Guid RequestedBy, long AmountCents, string Status);
