namespace CatalogService.Features.Products.CreateProduct.Contracts;

public sealed record CreateProductRequest(string Sku, string Name, long PriceCents);
