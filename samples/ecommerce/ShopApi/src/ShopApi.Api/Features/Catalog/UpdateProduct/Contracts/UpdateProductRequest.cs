namespace ShopApi.Features.Catalog.UpdateProduct.Contracts;

public sealed record UpdateProductRequest(string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished);
