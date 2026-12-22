namespace InventoryService.Application.Features.Warehouses.UpdateWarehouse.Contracts;

public sealed record UpdateWarehouseRequest(string Code, string Name, string City);
