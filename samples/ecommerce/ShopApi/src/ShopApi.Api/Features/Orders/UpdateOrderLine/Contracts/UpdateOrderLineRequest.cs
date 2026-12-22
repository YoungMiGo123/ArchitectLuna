namespace ShopApi.Features.Orders.UpdateOrderLine.Contracts;

public sealed record UpdateOrderLineRequest(Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents);
