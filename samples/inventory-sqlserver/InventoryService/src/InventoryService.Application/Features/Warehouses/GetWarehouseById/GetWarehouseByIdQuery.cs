using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Warehouses.GetWarehouseById;

public sealed record GetWarehouseByIdQuery(Guid Id) : IRequest<Result<GetWarehouseByIdResult>>;
