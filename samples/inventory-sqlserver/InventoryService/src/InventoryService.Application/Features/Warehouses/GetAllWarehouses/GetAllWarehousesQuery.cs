using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Warehouses.GetAllWarehouses;

public sealed record GetAllWarehousesQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllWarehousesResult>>>;
