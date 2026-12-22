using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Catalog.SearchProducts;

public sealed record SearchProductsQuery(string Term, Guid? CategoryId) : IRequest<Result<SearchProductsResult>>;
