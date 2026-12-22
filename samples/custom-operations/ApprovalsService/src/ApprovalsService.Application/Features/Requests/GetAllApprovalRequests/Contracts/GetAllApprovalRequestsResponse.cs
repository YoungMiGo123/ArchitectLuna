namespace ApprovalsService.Application.Features.Requests.GetAllApprovalRequests.Contracts;

public sealed record GetAllApprovalRequestsResponse(Guid Id, string Title, Guid RequestedBy, long AmountCents, string Status);
