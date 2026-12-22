using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.UpdateCategory;

public sealed record UpdateCategoryCommand(Guid Id, string Name, string Slug, Guid? ParentCategoryId) : IRequest<Result<UpdateCategoryResult>>;
