using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.GetAllOrderLines;

public sealed record GetAllOrderLinesQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllOrderLinesResult>>>;
