namespace ShopApi.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdResult(Guid Id, string FullName, string Email, bool MarketingOptIn);
