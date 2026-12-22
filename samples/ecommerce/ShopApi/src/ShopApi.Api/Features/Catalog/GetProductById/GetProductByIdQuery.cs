using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.GetProductById;

public sealed record GetProductByIdQuery(Guid Id) : IRequest<Result<GetProductByIdResult>>;
