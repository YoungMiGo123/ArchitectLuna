namespace AutoWorkshop.Application.Features.Parts.UpdatePart.Contracts;

public sealed record UpdatePartRequest(string Sku, string Name, long PriceCents, [property: System.Text.Json.Serialization.JsonRequired] int StockQuantity);
