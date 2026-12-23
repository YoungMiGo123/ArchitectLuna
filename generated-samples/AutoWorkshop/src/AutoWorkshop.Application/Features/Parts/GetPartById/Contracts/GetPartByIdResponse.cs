namespace AutoWorkshop.Application.Features.Parts.GetPartById.Contracts;

public sealed record GetPartByIdResponse(Guid Id, string Sku, string Name, long PriceCents, int StockQuantity);
