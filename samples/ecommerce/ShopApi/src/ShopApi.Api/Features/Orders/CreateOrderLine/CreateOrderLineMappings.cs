
using ShopApi.Features.Orders.CreateOrderLine.Contracts;


namespace ShopApi.Features.Orders.CreateOrderLine;

public static class CreateOrderLineMappings
{

    public static CreateOrderLineCommand ToCommand(this CreateOrderLineRequest request) =>
        new(request.OrderId, request.ProductId, request.Quantity, request.UnitPriceCents);



    public static CreateOrderLineResponse ToResponse(this CreateOrderLineResult result) =>
        new(result.Id);

}
