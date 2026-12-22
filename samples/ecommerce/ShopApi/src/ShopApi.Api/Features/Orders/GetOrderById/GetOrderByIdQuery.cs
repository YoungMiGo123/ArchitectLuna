using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.GetOrderById;

public sealed record GetOrderByIdQuery(Guid Id) : IRequest<Result<GetOrderByIdResult>>;
