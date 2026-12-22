using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.CreateProduct;

public sealed record CreateProductCommand(string Sku, string Name, string? Description, long PriceCents, string Currency, bool IsPublished) : IRequest<Result<CreateProductResult>>;
