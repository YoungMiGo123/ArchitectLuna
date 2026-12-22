namespace CatalogService.Modules.Catalog.Features.Products.GetProductById;

public sealed record GetProductByIdResult(Guid Id, string Sku, string Name, long PriceCents);
