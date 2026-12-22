namespace ShopApi.Features.Orders.GetOrderById.Contracts;

public sealed record GetOrderByIdResponse(Guid Id, Guid CustomerId, string Status, DateTimeOffset PlacedAt, long TotalCents, string Currency);
