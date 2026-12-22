using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Stock.UpdateStockItem;

public sealed record UpdateStockItemCommand(Guid Id, Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel) : IRequest<Result<UpdateStockItemResult>>;
