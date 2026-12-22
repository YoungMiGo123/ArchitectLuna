using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.GetAllCategories;

public sealed record GetAllCategoriesQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllCategoriesResult>>>;
