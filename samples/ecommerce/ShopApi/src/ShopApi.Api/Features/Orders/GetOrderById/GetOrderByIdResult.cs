namespace ShopApi.Features.Orders.GetOrderById;

public sealed record GetOrderByIdResult(Guid Id, Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency);
