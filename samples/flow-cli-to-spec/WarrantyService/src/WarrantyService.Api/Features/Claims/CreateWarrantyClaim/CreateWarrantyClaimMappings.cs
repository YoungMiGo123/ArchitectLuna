
using WarrantyService.Features.Claims.CreateWarrantyClaim.Contracts;


namespace WarrantyService.Features.Claims.CreateWarrantyClaim;

public static class CreateWarrantyClaimMappings
{

    public static CreateWarrantyClaimCommand ToCommand(this CreateWarrantyClaimRequest request) =>
        new(request.ProductSerial, request.PurchasedOn, request.CustomerEmail, request.ReportedFault);



    public static CreateWarrantyClaimResponse ToResponse(this CreateWarrantyClaimResult result) =>
        new(result.Id);

}
