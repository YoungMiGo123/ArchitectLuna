namespace AutoWorkshop.Application.Features.Customers.GetAllCustomers.Contracts;

public sealed record GetAllCustomersResponse(Guid Id, string FullName, string Email, string MobileNumber, global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact);
