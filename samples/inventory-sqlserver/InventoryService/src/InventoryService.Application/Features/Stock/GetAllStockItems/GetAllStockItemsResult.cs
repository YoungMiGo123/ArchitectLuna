namespace InventoryService.Application.Features.Stock.GetAllStockItems;

public sealed record GetAllStockItemsResult(Guid Id, Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel);
