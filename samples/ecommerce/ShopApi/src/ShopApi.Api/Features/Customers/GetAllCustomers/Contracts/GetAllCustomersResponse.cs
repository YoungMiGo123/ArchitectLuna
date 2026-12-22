namespace ShopApi.Features.Customers.GetAllCustomers.Contracts;

public sealed record GetAllCustomersResponse(Guid Id, string FullName, string Email, bool MarketingOptIn);
