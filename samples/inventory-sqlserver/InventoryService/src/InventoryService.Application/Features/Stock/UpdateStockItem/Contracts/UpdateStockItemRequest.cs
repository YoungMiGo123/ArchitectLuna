namespace InventoryService.Application.Features.Stock.UpdateStockItem.Contracts;

public sealed record UpdateStockItemRequest(Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel);
