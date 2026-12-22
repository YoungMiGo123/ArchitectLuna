
using InventoryService.Application.Features.Warehouses.GetWarehouseById.Contracts;


namespace InventoryService.Application.Features.Warehouses.GetWarehouseById;

public static class GetWarehouseByIdMappings
{


    public static GetWarehouseByIdResponse ToResponse(this GetWarehouseByIdResult result) =>
        new(result.Id, result.Code, result.Name, result.City);

}
