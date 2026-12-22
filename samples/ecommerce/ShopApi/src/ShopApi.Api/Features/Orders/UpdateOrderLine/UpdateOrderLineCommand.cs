using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.UpdateOrderLine;

public sealed record UpdateOrderLineCommand(Guid Id, Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents) : IRequest<Result<UpdateOrderLineResult>>;
