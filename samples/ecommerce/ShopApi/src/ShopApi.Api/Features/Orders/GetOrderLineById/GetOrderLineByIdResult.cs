namespace ShopApi.Features.Orders.GetOrderLineById;

public sealed record GetOrderLineByIdResult(Guid Id, Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents);
