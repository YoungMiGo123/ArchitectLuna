namespace ShopApi.Features.Customers.UpdateCustomer.Contracts;

public sealed record UpdateCustomerRequest(string FullName, string Email, bool MarketingOptIn);
