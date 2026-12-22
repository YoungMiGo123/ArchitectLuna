
using ShopApi.Features.Customers.GetCustomerById.Contracts;


namespace ShopApi.Features.Customers.GetCustomerById;

public static class GetCustomerByIdMappings
{


    public static GetCustomerByIdResponse ToResponse(this GetCustomerByIdResult result) =>
        new(result.Id, result.FullName, result.Email, result.MarketingOptIn);

}
