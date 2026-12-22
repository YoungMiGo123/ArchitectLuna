namespace ShopApi.Features.Catalog.GetAllProducts.Contracts;

public sealed record GetAllProductsResponse(Guid Id, string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished);
