namespace ShopApi.Features.Customers.CreateCustomer.Contracts;

public sealed record CreateCustomerRequest(string FullName, string Email, bool MarketingOptIn);
