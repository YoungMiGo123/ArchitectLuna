namespace ShopApi.Features.Catalog.GetProductById;

public sealed record GetProductByIdResult(Guid Id, string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished);
