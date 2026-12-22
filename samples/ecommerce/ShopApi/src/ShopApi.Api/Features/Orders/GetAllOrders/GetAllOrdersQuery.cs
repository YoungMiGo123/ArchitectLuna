using Mediator;
using ShopApi.Common.Results;

namespace ShopApi.Features.Orders.GetAllOrders;

public sealed record GetAllOrdersQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllOrdersResult>>>;
