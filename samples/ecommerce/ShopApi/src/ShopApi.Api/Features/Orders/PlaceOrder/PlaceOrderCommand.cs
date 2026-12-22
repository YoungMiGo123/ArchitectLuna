using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.PlaceOrder;

public sealed record PlaceOrderCommand(Guid CustomerId, Guid CartId) : IRequest<Result<PlaceOrderResult>>;
