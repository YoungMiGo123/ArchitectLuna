using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.DeleteCategory;

public sealed record DeleteCategoryCommand(Guid Id) : IRequest<Result<DeleteCategoryResult>>;
