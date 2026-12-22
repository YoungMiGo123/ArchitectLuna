
using ShopApi.Features.Customers.GetAllCustomers.Contracts;


namespace ShopApi.Features.Customers.GetAllCustomers;

public static class GetAllCustomersMappings
{


    public static GetAllCustomersResponse ToResponse(this GetAllCustomersResult result) =>
        new(result.Id, result.FullName, result.Email, result.MarketingOptIn);

}
