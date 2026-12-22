
using BillingService.Application.Features.Customers.CreateCustomer.Contracts;


namespace BillingService.Application.Features.Customers.CreateCustomer;

public static class CreateCustomerMappings
{

    public static CreateCustomerCommand ToCommand(this CreateCustomerRequest request) =>
        new(request.Name, request.Email);



    public static CreateCustomerResponse ToResponse(this CreateCustomerResult result) =>
        new(result.Id);

}
