
using InventoryService.Application.Features.Stock.UpdateStockItem.Contracts;


namespace InventoryService.Application.Features.Stock.UpdateStockItem;

public static class UpdateStockItemMappings
{

    public static UpdateStockItemCommand ToCommand(this UpdateStockItemRequest request, Guid id) =>
        new(id, request.WarehouseId, request.Sku, request.QuantityOnHand, request.ReorderLevel);



    public static UpdateStockItemResponse ToResponse(this UpdateStockItemResult result) =>
        new(result.Id);

}
