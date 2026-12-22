using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.UpdateProduct;

public sealed record UpdateProductCommand(Guid Id, string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished) : IRequest<Result<UpdateProductResult>>;
