
using WarrantyService.Features.Claims.ApproveClaim.Contracts;


namespace WarrantyService.Features.Claims.ApproveClaim;

public static class ApproveClaimMappings
{

    public static ApproveClaimCommand ToCommand(this ApproveClaimRequest request, Guid id) =>
        new(id, request.ApprovedBy);



    public static ApproveClaimResponse ToResponse(this ApproveClaimResult result) =>
        new(result.Id);

}
