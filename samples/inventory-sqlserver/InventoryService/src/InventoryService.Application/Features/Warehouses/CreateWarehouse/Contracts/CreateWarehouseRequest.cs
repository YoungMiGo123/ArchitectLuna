namespace InventoryService.Application.Features.Warehouses.CreateWarehouse.Contracts;

public sealed record CreateWarehouseRequest(string Code, string Name, string City);
