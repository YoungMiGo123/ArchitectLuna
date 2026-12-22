using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Customers.DeleteCustomer;

public sealed record DeleteCustomerCommand(Guid Id) : IRequest<Result<DeleteCustomerResult>>;
