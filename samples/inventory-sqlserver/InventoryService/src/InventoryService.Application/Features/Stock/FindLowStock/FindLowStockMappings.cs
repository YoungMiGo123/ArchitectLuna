
using InventoryService.Application.Features.Stock.FindLowStock.Contracts;


namespace InventoryService.Application.Features.Stock.FindLowStock;

public static class FindLowStockMappings
{


    public static FindLowStockResponse ToResponse(this FindLowStockResult result) =>
        new(result.WarehouseId);

}
