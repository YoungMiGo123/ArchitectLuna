using AutoWorkshop.Application.Features.Customers.UpdateCustomer.Contracts;

namespace AutoWorkshop.Application.Features.Customers.UpdateCustomer;

public static class UpdateCustomerMappings
{
    public static UpdateCustomerCommand ToCommand(this UpdateCustomerRequest request, Guid id) =>
        new(id, request.FullName, request.Email, request.MobileNumber, request.PreferredContact);

    public static UpdateCustomerResponse ToResponse(this UpdateCustomerResult result) =>
        new(result.Id);
}
