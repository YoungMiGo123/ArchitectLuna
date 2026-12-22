namespace CatalogService.Features.Products.GetProductById.Contracts;

public sealed record GetProductByIdResponse(Guid Id, string Sku, string Name, long PriceCents);
