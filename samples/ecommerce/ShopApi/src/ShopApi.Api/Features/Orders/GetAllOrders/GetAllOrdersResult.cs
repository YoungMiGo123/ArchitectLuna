namespace ShopApi.Features.Orders.GetAllOrders;

public sealed record GetAllOrdersResult(Guid Id, Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency);
