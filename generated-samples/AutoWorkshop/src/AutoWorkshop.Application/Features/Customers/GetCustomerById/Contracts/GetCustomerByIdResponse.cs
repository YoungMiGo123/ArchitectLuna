namespace AutoWorkshop.Application.Features.Customers.GetCustomerById.Contracts;

public sealed record GetCustomerByIdResponse(Guid Id, string FullName, string Email, string MobileNumber, global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact);
