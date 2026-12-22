namespace ShopApi.Features.Orders.GetOrderLineById.Contracts;

public sealed record GetOrderLineByIdResponse(Guid Id, Guid OrderId, Guid ProductId, int Quantity, long UnitPriceCents);
