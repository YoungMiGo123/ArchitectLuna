using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.CreateOrder;

public sealed record CreateOrderCommand(Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency) : IRequest<Result<CreateOrderResult>>;
