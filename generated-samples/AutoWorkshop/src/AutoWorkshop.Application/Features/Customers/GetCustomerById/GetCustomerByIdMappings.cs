using AutoWorkshop.Application.Features.Customers.GetCustomerById.Contracts;

namespace AutoWorkshop.Application.Features.Customers.GetCustomerById;

public static class GetCustomerByIdMappings
{
    public static GetCustomerByIdResponse ToResponse(this GetCustomerByIdResult result) =>
        new(result.Id, result.FullName, result.Email, result.MobileNumber, result.PreferredContact);
}
