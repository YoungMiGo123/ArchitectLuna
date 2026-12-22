using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Customers.UpdateCustomer;

public sealed record UpdateCustomerCommand(Guid Id, string FullName, string Email, bool MarketingOptIn) : IRequest<Result<UpdateCustomerResult>>;
