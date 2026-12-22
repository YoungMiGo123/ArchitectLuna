
using InventoryService.Application.Features.Stock.CreateStockItem.Contracts;


namespace InventoryService.Application.Features.Stock.CreateStockItem;

public static class CreateStockItemMappings
{

    public static CreateStockItemCommand ToCommand(this CreateStockItemRequest request) =>
        new(request.WarehouseId, request.Sku, request.QuantityOnHand, request.ReorderLevel);



    public static CreateStockItemResponse ToResponse(this CreateStockItemResult result) =>
        new(result.Id);

}
