namespace CatalogService.Features.Catalog.Products.UpdateProduct;

public sealed record UpdateProductCommand(Guid Id, string Sku, string Name, long PriceCents);
