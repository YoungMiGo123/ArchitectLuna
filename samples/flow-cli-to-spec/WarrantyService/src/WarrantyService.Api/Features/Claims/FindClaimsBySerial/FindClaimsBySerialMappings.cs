
using WarrantyService.Features.Claims.FindClaimsBySerial.Contracts;


namespace WarrantyService.Features.Claims.FindClaimsBySerial;

public static class FindClaimsBySerialMappings
{


    public static FindClaimsBySerialResponse ToResponse(this FindClaimsBySerialResult result) =>
        new(result.ProductSerial);

}
