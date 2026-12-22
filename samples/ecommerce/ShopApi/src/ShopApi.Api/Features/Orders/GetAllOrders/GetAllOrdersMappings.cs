
using ShopApi.Features.Orders.GetAllOrders.Contracts;


namespace ShopApi.Features.Orders.GetAllOrders;

public static class GetAllOrdersMappings
{


    public static GetAllOrdersResponse ToResponse(this GetAllOrdersResult result) =>
        new(result.Id, result.CustomerId, result.Status, result.PlacedAt, result.TotalCents, result.Currency);

}
