
using BillingService.Application.Features.Customers.GetCustomerById.Contracts;


namespace BillingService.Application.Features.Customers.GetCustomerById;

public static class GetCustomerByIdMappings
{


    public static GetCustomerByIdResponse ToResponse(this GetCustomerByIdResult result) =>
        new(result.Id, result.Name, result.Email);

}
