
using ShopApi.Features.Orders.ListCustomerOrders.Contracts;


namespace ShopApi.Features.Orders.ListCustomerOrders;

public static class ListCustomerOrdersMappings
{


    public static ListCustomerOrdersResponse ToResponse(this ListCustomerOrdersResult result) =>
        new(result.CustomerId);

}
