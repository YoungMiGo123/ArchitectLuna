namespace ShopApi.Features.Catalog.GetAllProducts;

public sealed record GetAllProductsResult(Guid Id, string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished);
