namespace InventoryService.Application.Features.Warehouses.GetWarehouseById;

public sealed record GetWarehouseByIdResult(Guid Id, string Code, string Name, string City);
