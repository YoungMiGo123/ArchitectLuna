using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Stock.CreateStockItem;

public sealed record CreateStockItemCommand(Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel) : IRequest<Result<CreateStockItemResult>>;
