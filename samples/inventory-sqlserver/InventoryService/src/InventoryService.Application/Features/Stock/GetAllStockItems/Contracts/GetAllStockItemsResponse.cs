namespace InventoryService.Application.Features.Stock.GetAllStockItems.Contracts;

public sealed record GetAllStockItemsResponse(Guid Id, Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel);
