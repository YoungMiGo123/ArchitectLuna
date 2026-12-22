namespace ShopApi.Features.Orders.MarkOrderShipped.Contracts;

public sealed record MarkOrderShippedRequest(string TrackingNumber, string Carrier);
