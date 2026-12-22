namespace CatalogService.Modules.Catalog.Features.Products.GetAllProducts.Contracts;

public sealed record GetAllProductsResponse(Guid Id, string Sku, string Name, long PriceCents);
