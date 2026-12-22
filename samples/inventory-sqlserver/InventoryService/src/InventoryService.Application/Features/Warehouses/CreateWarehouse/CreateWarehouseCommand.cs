using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Warehouses.CreateWarehouse;

public sealed record CreateWarehouseCommand(string Code, string Name, string City) : IRequest<Result<CreateWarehouseResult>>;
