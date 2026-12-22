namespace WarrantyService.Features.Claims.ApproveClaim;

public sealed record ApproveClaimCommand(Guid Id, Guid ApprovedBy);
