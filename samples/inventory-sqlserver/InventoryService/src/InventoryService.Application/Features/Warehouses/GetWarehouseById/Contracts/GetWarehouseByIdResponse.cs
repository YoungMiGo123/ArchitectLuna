namespace InventoryService.Application.Features.Warehouses.GetWarehouseById.Contracts;

public sealed record GetWarehouseByIdResponse(Guid Id, string Code, string Name, string City);
