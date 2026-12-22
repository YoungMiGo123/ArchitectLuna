namespace ShopApi.Features.Orders.CreateOrder.Contracts;

public sealed record CreateOrderRequest(Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency);
