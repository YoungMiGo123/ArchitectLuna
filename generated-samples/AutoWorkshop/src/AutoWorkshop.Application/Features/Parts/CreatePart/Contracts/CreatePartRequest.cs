namespace AutoWorkshop.Application.Features.Parts.CreatePart.Contracts;

public sealed record CreatePartRequest(string Sku, string Name, long PriceCents, int StockQuantity = 0);
