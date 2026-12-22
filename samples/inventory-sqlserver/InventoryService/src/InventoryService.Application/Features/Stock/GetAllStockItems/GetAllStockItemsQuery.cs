using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Stock.GetAllStockItems;

public sealed record GetAllStockItemsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllStockItemsResult>>>;
