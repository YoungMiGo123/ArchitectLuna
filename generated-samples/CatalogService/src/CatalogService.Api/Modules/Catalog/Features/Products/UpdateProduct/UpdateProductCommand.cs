namespace CatalogService.Modules.Catalog.Features.Products.UpdateProduct;

public sealed record UpdateProductCommand(Guid Id, string Sku, string Name, long PriceCents);
