
using WarrantyService.Features.Claims.UpdateWarrantyClaim.Contracts;


namespace WarrantyService.Features.Claims.UpdateWarrantyClaim;

public static class UpdateWarrantyClaimMappings
{

    public static UpdateWarrantyClaimCommand ToCommand(this UpdateWarrantyClaimRequest request, Guid id) =>
        new(id, request.ProductSerial, request.PurchasedOn, request.CustomerEmail, request.ReportedFault);



    public static UpdateWarrantyClaimResponse ToResponse(this UpdateWarrantyClaimResult result) =>
        new(result.Id);

}
