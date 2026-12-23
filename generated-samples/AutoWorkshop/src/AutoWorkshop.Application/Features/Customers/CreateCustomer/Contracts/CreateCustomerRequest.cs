namespace AutoWorkshop.Application.Features.Customers.CreateCustomer.Contracts;

public sealed record CreateCustomerRequest(string FullName, string Email, string MobileNumber, global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact = global::AutoWorkshop.Domain.Enums.CustomerPreferredContact.Email);
