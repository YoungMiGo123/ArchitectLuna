using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Stock.DeleteStockItem;

public sealed record DeleteStockItemCommand(Guid Id) : IRequest<Result<DeleteStockItemResult>>;
