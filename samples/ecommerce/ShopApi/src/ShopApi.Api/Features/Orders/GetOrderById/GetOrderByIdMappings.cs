
using ShopApi.Features.Orders.GetOrderById.Contracts;


namespace ShopApi.Features.Orders.GetOrderById;

public static class GetOrderByIdMappings
{


    public static GetOrderByIdResponse ToResponse(this GetOrderByIdResult result) =>
        new(result.Id, result.CustomerId, result.Status, result.PlacedAt, result.TotalCents, result.Currency);

}
