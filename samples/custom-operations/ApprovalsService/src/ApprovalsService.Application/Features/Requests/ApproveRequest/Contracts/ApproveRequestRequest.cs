namespace ApprovalsService.Application.Features.Requests.ApproveRequest.Contracts;

public sealed record ApproveRequestRequest(Guid ApprovedBy, string? Comment);
