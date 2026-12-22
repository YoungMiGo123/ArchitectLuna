namespace CatalogService.Modules.Catalog.Features.Products.CreateProduct;

public sealed record CreateProductCommand(string Sku, string Name, long PriceCents);
