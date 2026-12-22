using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Warehouses.DeleteWarehouse;

public sealed record DeleteWarehouseCommand(Guid Id) : IRequest<Result<DeleteWarehouseResult>>;
