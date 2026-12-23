namespace AutoWorkshop.Application.Features.Parts.GetAllParts.Contracts;

public sealed record GetAllPartsResponse(Guid Id, string Sku, string Name, long PriceCents, int StockQuantity);
