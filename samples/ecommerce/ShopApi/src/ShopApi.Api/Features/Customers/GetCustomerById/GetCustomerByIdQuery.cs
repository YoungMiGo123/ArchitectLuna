using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdQuery(Guid Id) : IRequest<Result<GetCustomerByIdResult>>;
