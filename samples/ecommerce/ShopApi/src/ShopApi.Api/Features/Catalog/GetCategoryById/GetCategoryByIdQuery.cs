using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.GetCategoryById;

public sealed record GetCategoryByIdQuery(Guid Id) : IRequest<Result<GetCategoryByIdResult>>;
