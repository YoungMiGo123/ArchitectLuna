namespace CatalogService.Features.Catalog.Products.GetAllProducts;

public sealed record GetAllProductsResult(Guid Id, string Sku, string Name, long PriceCents);
