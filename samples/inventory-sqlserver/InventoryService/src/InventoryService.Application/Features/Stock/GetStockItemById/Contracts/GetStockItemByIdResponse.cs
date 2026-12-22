namespace InventoryService.Application.Features.Stock.GetStockItemById.Contracts;

public sealed record GetStockItemByIdResponse(Guid Id, Guid WarehouseId, string Sku, int QuantityOnHand, int ReorderLevel);
