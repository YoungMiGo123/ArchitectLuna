using InventoryService.Application.Common.Results;
using Mediator;

namespace InventoryService.Application.Features.Stock.AdjustStock;

public sealed record AdjustStockCommand(Guid Id, int Delta, string Reason) : IRequest<Result<AdjustStockResult>>;
