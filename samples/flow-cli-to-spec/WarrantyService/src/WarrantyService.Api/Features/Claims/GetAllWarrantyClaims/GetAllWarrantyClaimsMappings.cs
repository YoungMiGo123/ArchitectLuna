
using WarrantyService.Features.Claims.GetAllWarrantyClaims.Contracts;


namespace WarrantyService.Features.Claims.GetAllWarrantyClaims;

public static class GetAllWarrantyClaimsMappings
{


    public static GetAllWarrantyClaimsResponse ToResponse(this GetAllWarrantyClaimsResult result) =>
        new(result.Id, result.ProductSerial, result.PurchasedOn, result.CustomerEmail, result.ReportedFault);

}
