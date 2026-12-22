
using ShopApi.Features.Orders.UpdateOrder.Contracts;


namespace ShopApi.Features.Orders.UpdateOrder;

public static class UpdateOrderMappings
{

    public static UpdateOrderCommand ToCommand(this UpdateOrderRequest request, Guid id) =>
        new(id, request.CustomerId, request.Status, request.PlacedAt, request.TotalCents, request.Currency);



    public static UpdateOrderResponse ToResponse(this UpdateOrderResult result) =>
        new(result.Id);

}
