using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.DeleteOrder;

public sealed record DeleteOrderCommand(Guid Id) : IRequest<Result<DeleteOrderResult>>;
