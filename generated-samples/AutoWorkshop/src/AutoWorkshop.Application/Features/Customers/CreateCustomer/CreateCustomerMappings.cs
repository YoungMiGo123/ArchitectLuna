using AutoWorkshop.Application.Features.Customers.CreateCustomer.Contracts;

namespace AutoWorkshop.Application.Features.Customers.CreateCustomer;

public static class CreateCustomerMappings
{
    public static CreateCustomerCommand ToCommand(this CreateCustomerRequest request) =>
        new(request.FullName, request.Email, request.MobileNumber, request.PreferredContact);

    public static CreateCustomerResponse ToResponse(this CreateCustomerResult result) =>
        new(result.Id);
}
