
using ShopApi.Features.Orders.PlaceOrder.Contracts;


namespace ShopApi.Features.Orders.PlaceOrder;

public static class PlaceOrderMappings
{

    public static PlaceOrderCommand ToCommand(this PlaceOrderRequest request) =>
        new(request.CustomerId, request.CartId);



    public static PlaceOrderResponse ToResponse(this PlaceOrderResult result) =>
        new(result.Id);

}
