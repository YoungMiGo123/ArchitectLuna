
using ShopApi.Features.Orders.CreateOrder.Contracts;


namespace ShopApi.Features.Orders.CreateOrder;

public static class CreateOrderMappings
{

    public static CreateOrderCommand ToCommand(this CreateOrderRequest request) =>
        new(request.CustomerId, request.Status, request.PlacedAt, request.TotalCents, request.Currency);



    public static CreateOrderResponse ToResponse(this CreateOrderResult result) =>
        new(result.Id);

}
