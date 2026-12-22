
using ShopApi.Features.Orders.MarkOrderShipped.Contracts;


namespace ShopApi.Features.Orders.MarkOrderShipped;

public static class MarkOrderShippedMappings
{

    public static MarkOrderShippedCommand ToCommand(this MarkOrderShippedRequest request, Guid id) =>
        new(id, request.TrackingNumber, request.Carrier);



    public static MarkOrderShippedResponse ToResponse(this MarkOrderShippedResult result) =>
        new(result.Id);

}
