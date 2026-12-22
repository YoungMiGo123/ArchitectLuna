namespace ShopApi.Features.Orders.CreateOrderLine.Contracts;

public sealed record CreateOrderLineRequest(Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents);
