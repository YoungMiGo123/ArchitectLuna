namespace InventoryService.Application.Features.Stock.CreateStockItem.Contracts;

public sealed record CreateStockItemRequest(Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel);
