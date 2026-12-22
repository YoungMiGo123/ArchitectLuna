namespace InventoryService.Application.Features.Warehouses.GetAllWarehouses.Contracts;

public sealed record GetAllWarehousesResponse(Guid Id, string Code, string Name, string City);
