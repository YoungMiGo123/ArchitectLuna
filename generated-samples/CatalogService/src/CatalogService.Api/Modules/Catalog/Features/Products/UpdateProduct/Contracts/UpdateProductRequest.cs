namespace CatalogService.Modules.Catalog.Features.Products.UpdateProduct.Contracts;

public sealed record UpdateProductRequest(string Sku, string Name, long PriceCents);
