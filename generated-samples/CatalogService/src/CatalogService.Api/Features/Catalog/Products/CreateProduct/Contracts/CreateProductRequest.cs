namespace CatalogService.Features.Catalog.Products.CreateProduct.Contracts;

public sealed record CreateProductRequest(string Sku, string Name, long PriceCents);
