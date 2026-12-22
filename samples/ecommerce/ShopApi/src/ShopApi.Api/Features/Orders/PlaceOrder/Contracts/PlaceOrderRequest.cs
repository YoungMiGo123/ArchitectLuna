namespace ShopApi.Features.Orders.PlaceOrder.Contracts;

public sealed record PlaceOrderRequest(Guid CustomerId, Guid CartId);
