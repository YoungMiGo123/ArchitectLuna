namespace InventoryService.Application.Features.Warehouses.GetAllWarehouses;

public sealed record GetAllWarehousesResult(Guid Id, string Code, string Name, string City);
