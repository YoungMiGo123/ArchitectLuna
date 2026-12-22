using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.CreateOrderLine;

public sealed record CreateOrderLineCommand(Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents) : IRequest<Result<CreateOrderLineResult>>;
