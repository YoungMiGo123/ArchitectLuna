namespace ApprovalsService.Application.Features.Requests.GetApprovalRequestById.Contracts;

public sealed record GetApprovalRequestByIdResponse(Guid Id, string Title, Guid RequestedBy, long AmountCents, string Status);
