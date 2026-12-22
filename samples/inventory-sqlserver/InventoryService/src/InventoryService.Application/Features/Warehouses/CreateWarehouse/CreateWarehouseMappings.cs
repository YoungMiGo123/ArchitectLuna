
using InventoryService.Application.Features.Warehouses.CreateWarehouse.Contracts;


namespace InventoryService.Application.Features.Warehouses.CreateWarehouse;

public static class CreateWarehouseMappings
{

    public static CreateWarehouseCommand ToCommand(this CreateWarehouseRequest request) =>
        new(request.Code, request.Name, request.City);



    public static CreateWarehouseResponse ToResponse(this CreateWarehouseResult result) =>
        new(result.Id);

}
