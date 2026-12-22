using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Stock.GetStockItemById;

public sealed record GetStockItemByIdQuery(Guid Id) : IRequest<Result<GetStockItemByIdResult>>;
