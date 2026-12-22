
using BillingService.Application.Features.Customers.UpdateCustomer.Contracts;


namespace BillingService.Application.Features.Customers.UpdateCustomer;

public static class UpdateCustomerMappings
{

    public static UpdateCustomerCommand ToCommand(this UpdateCustomerRequest request, Guid id) =>
        new(id, request.Name, request.Email);



    public static UpdateCustomerResponse ToResponse(this UpdateCustomerResult result) =>
        new(result.Id);

}
