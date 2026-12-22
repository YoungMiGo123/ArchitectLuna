
using InventoryService.Application.Features.Stock.GetAllStockItems.Contracts;


namespace InventoryService.Application.Features.Stock.GetAllStockItems;

public static class GetAllStockItemsMappings
{


    public static GetAllStockItemsResponse ToResponse(this GetAllStockItemsResult result) =>
        new(result.Id, result.WarehouseId, result.Sku, result.QuantityOnHand, result.ReorderLevel);

}
