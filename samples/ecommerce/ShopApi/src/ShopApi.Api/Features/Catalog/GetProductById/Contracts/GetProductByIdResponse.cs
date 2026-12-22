namespace ShopApi.Features.Catalog.GetProductById.Contracts;

public sealed record GetProductByIdResponse(Guid Id, string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished);
