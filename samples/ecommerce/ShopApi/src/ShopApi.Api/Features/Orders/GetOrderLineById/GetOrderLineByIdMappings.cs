
using ShopApi.Features.Orders.GetOrderLineById.Contracts;


namespace ShopApi.Features.Orders.GetOrderLineById;

public static class GetOrderLineByIdMappings
{


    public static GetOrderLineByIdResponse ToResponse(this GetOrderLineByIdResult result) =>
        new(result.Id, result.OrderId, result.ProductId, result.Quantity, result.UnitPriceCents);

}
