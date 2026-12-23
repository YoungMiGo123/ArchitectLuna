using AutoWorkshop.Application.Features.Customers.GetAllCustomers.Contracts;

namespace AutoWorkshop.Application.Features.Customers.GetAllCustomers;

public static class GetAllCustomersMappings
{
    public static GetAllCustomersResponse ToResponse(this GetAllCustomersResult result) =>
        new(result.Id, result.FullName, result.Email, result.MobileNumber, result.PreferredContact);
}
