using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Stock.FindLowStock;

public sealed record FindLowStockQuery(Guid WarehouseId) : IRequest<Result<FindLowStockResult>>;
