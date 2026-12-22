
using ShopApi.Features.Orders.CancelOrder.Contracts;


namespace ShopApi.Features.Orders.CancelOrder;

public static class CancelOrderMappings
{

    public static CancelOrderCommand ToCommand(this CancelOrderRequest request, Guid id) =>
        new(id, request.Reason);



    public static CancelOrderResponse ToResponse(this CancelOrderResult result) =>
        new(result.Id);

}
