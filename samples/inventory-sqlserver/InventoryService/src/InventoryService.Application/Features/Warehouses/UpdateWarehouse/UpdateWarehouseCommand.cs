using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Warehouses.UpdateWarehouse;

public sealed record UpdateWarehouseCommand(Guid Id, string Code, string Name, string City) : IRequest<Result<UpdateWarehouseResult>>;
