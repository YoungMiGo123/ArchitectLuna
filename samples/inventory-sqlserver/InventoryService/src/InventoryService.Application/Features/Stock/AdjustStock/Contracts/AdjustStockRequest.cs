namespace InventoryService.Application.Features.Stock.AdjustStock.Contracts;

public sealed record AdjustStockRequest(int Delta, string Reason);
