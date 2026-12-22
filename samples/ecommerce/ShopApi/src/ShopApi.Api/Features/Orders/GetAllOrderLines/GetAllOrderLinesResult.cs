namespace ShopApi.Features.Orders.GetAllOrderLines;

public sealed record GetAllOrderLinesResult(Guid Id, Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents);
