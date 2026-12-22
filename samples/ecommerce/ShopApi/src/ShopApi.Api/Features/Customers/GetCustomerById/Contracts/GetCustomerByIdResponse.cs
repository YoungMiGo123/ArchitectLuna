namespace ShopApi.Features.Customers.GetCustomerById.Contracts;

public sealed record GetCustomerByIdResponse(Guid Id, string FullName, string Email, bool MarketingOptIn);
