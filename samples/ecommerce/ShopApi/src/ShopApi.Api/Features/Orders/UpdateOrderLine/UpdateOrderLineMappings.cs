
using ShopApi.Features.Orders.UpdateOrderLine.Contracts;


namespace ShopApi.Features.Orders.UpdateOrderLine;

public static class UpdateOrderLineMappings
{

    public static UpdateOrderLineCommand ToCommand(this UpdateOrderLineRequest request, Guid id) =>
        new(id, request.OrderId, request.ProductId, request.Quantity, request.UnitPriceCents);



    public static UpdateOrderLineResponse ToResponse(this UpdateOrderLineResult result) =>
        new(result.Id);

}
