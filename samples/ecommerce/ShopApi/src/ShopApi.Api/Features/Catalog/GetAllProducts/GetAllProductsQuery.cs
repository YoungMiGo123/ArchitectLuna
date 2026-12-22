using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.GetAllProducts;

public sealed record GetAllProductsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllProductsResult>>>;
