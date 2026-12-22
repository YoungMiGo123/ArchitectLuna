
using InventoryService.Application.Features.Warehouses.GetAllWarehouses.Contracts;


namespace InventoryService.Application.Features.Warehouses.GetAllWarehouses;

public static class GetAllWarehousesMappings
{


    public static GetAllWarehousesResponse ToResponse(this GetAllWarehousesResult result) =>
        new(result.Id, result.Code, result.Name, result.City);

}
