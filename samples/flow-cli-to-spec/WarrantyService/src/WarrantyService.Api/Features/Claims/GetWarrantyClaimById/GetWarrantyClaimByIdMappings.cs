
using WarrantyService.Features.Claims.GetWarrantyClaimById.Contracts;


namespace WarrantyService.Features.Claims.GetWarrantyClaimById;

public static class GetWarrantyClaimByIdMappings
{


    public static GetWarrantyClaimByIdResponse ToResponse(this GetWarrantyClaimByIdResult result) =>
        new(result.Id, result.ProductSerial, result.PurchasedOn, result.CustomerEmail, result.ReportedFault);

}
