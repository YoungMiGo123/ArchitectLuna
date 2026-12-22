using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.UpdateOrder;

public sealed record UpdateOrderCommand(Guid Id, Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency) : IRequest<Result<UpdateOrderResult>>;
