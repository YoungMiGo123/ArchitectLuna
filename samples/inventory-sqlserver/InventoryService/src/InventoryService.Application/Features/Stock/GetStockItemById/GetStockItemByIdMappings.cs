
using InventoryService.Application.Features.Stock.GetStockItemById.Contracts;


namespace InventoryService.Application.Features.Stock.GetStockItemById;

public static class GetStockItemByIdMappings
{


    public static GetStockItemByIdResponse ToResponse(this GetStockItemByIdResult result) =>
        new(result.Id, result.WarehouseId, result.Sku, result.QuantityOnHand, result.ReorderLevel);

}
