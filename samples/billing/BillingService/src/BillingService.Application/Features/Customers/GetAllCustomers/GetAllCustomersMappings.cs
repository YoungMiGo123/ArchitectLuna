
using BillingService.Application.Features.Customers.GetAllCustomers.Contracts;


namespace BillingService.Application.Features.Customers.GetAllCustomers;

public static class GetAllCustomersMappings
{


    public static GetAllCustomersResponse ToResponse(this GetAllCustomersResult result) =>
        new(result.Id, result.Name, result.Email);

}
