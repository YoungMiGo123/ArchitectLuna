
using ShopApi.Features.Customers.UpdateCustomer.Contracts;


namespace ShopApi.Features.Customers.UpdateCustomer;

public static class UpdateCustomerMappings
{

    public static UpdateCustomerCommand ToCommand(this UpdateCustomerRequest request, Guid id) =>
        new(id, request.FullName, request.Email, request.MarketingOptIn);



    public static UpdateCustomerResponse ToResponse(this UpdateCustomerResult result) =>
        new(result.Id);

}
