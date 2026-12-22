
using ShopApi.Features.Customers.CreateCustomer.Contracts;


namespace ShopApi.Features.Customers.CreateCustomer;

public static class CreateCustomerMappings
{

    public static CreateCustomerCommand ToCommand(this CreateCustomerRequest request) =>
        new(request.FullName, request.Email, request.MarketingOptIn);



    public static CreateCustomerResponse ToResponse(this CreateCustomerResult result) =>
        new(result.Id);

}
