namespace AutoWorkshop.Application.Features.Customers.UpdateCustomer.Contracts;

public sealed record UpdateCustomerRequest(string FullName, string Email, string MobileNumber, [property: System.Text.Json.Serialization.JsonRequired] global::AutoWorkshop.Domain.Enums.CustomerPreferredContact PreferredContact);
