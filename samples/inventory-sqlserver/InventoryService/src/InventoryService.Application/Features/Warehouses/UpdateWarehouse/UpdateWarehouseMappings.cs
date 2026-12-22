
using InventoryService.Application.Features.Warehouses.UpdateWarehouse.Contracts;


namespace InventoryService.Application.Features.Warehouses.UpdateWarehouse;

public static class UpdateWarehouseMappings
{

    public static UpdateWarehouseCommand ToCommand(this UpdateWarehouseRequest request, Guid id) =>
        new(id, request.Code, request.Name, request.City);



    public static UpdateWarehouseResponse ToResponse(this UpdateWarehouseResult result) =>
        new(result.Id);

}
