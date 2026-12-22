namespace ShopApi.Features.Catalog.CreateProduct.Contracts;

public sealed record CreateProductRequest(string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished);
