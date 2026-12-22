namespace ShopApi.Features.Orders.UpdateOrder.Contracts;

public sealed record UpdateOrderRequest(Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency);
