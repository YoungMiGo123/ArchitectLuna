using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Customers.CreateCustomer;

public sealed record CreateCustomerCommand(string FullName, string Email, bool MarketingOptIn) : IRequest<Result<CreateCustomerResult>>;
