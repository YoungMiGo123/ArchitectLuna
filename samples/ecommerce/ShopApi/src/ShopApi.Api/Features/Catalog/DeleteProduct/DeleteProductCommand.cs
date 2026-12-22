using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.DeleteProduct;

public sealed record DeleteProductCommand(Guid Id) : IRequest<Result<DeleteProductResult>>;
