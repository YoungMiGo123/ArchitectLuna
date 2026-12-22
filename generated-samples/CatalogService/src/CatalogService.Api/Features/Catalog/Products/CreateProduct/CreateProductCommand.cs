namespace CatalogService.Features.Catalog.Products.CreateProduct;

public sealed record CreateProductCommand(string Sku, string Name, long PriceCents);
