using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.CreateCategory;

public sealed record CreateCategoryCommand(string Name, string Slug, Guid? ParentCategoryId) : IRequest<Result<CreateCategoryResult>>;
