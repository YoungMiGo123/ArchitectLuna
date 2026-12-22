namespace ShopApi.Features.Customers.GetAllCustomers;

public sealed record GetAllCustomersResult(Guid Id, string FullName, string Email, bool MarketingOptIn);
