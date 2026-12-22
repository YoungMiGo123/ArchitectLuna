namespace ShopApi.Features.Orders.GetAllOrders.Contracts;

public sealed record GetAllOrdersResponse(Guid Id, Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency);
