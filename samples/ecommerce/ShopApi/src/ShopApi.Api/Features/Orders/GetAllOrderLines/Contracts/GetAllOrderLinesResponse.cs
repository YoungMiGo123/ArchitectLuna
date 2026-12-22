namespace ShopApi.Features.Orders.GetAllOrderLines.Contracts;

public sealed record GetAllOrderLinesResponse(Guid Id, Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents);
