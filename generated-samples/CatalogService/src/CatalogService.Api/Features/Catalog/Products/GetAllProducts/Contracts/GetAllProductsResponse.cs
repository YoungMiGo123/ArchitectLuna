namespace CatalogService.Features.Catalog.Products.GetAllProducts.Contracts;

public sealed record GetAllProductsResponse(Guid Id, string Sku, string Name, long PriceCents);
