namespace InventoryService.Application.Features.Stock.GetStockItemById;

public sealed record GetStockItemByIdResult(Guid Id, Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel);
