
using InventoryService.Application.Features.Stock.AdjustStock.Contracts;


namespace InventoryService.Application.Features.Stock.AdjustStock;

public static class AdjustStockMappings
{

    public static AdjustStockCommand ToCommand(this AdjustStockRequest request, Guid id) =>
        new(id, request.Delta, request.Reason);



    public static AdjustStockResponse ToResponse(this AdjustStockResult result) =>
        new(result.Id);

}
