namespace CatalogService.Modules.Catalog.Features.Products.GetProductById.Contracts;

public sealed record GetProductByIdResponse(Guid Id, string Sku, string Name, long PriceCents);
