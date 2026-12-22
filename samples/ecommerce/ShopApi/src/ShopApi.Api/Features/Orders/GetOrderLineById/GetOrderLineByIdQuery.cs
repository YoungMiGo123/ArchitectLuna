using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.GetOrderLineById;

public sealed record GetOrderLineByIdQuery(Guid Id) : IRequest<Result<GetOrderLineByIdResult>>;
