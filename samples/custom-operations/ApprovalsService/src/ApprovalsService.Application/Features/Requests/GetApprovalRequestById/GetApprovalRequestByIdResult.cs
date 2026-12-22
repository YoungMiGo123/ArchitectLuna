namespace ApprovalsService.Application.Features.Requests.GetApprovalRequestById;

public sealed record GetApprovalRequestByIdResult(Guid Id, string Title, Guid RequestedBy, long AmountCents, string Status);
