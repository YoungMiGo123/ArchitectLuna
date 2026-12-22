namespace CatalogService.Modules.Catalog.Features.Products.GetAllProducts;

public sealed record GetAllProductsResult(Guid Id, string Sku, string Name, long PriceCents);
