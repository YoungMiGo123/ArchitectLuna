
using ShopApi.Features.Orders.GetAllOrderLines.Contracts;


namespace ShopApi.Features.Orders.GetAllOrderLines;

public static class GetAllOrderLinesMappings
{


    public static GetAllOrderLinesResponse ToResponse(this GetAllOrderLinesResult result) =>
        new(result.Id, result.OrderId, result.ProductId, result.Quantity, result.UnitPriceCents);

}
