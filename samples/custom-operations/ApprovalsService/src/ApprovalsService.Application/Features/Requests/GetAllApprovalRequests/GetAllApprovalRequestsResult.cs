namespace ApprovalsService.Application.Features.Requests.GetAllApprovalRequests;

public sealed record GetAllApprovalRequestsResult(Guid Id, string Title, Guid RequestedBy, long AmountCents, string Status);
