using AutoWorkshop.Application.Features.Parts.GetAllParts.Contracts;

namespace AutoWorkshop.Application.Features.Parts.GetAllParts;

public static class GetAllPartsMappings
{
    public static GetAllPartsResponse ToResponse(this GetAllPartsResult result) =>
        new(result.Id, result.Sku, result.Name, result.PriceCents, result.StockQuantity);
}
