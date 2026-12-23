using AutoWorkshop.Application.Features.Parts.GetPartById.Contracts;

namespace AutoWorkshop.Application.Features.Parts.GetPartById;

public static class GetPartByIdMappings
{
    public static GetPartByIdResponse ToResponse(this GetPartByIdResult result) =>
        new(result.Id, result.Sku, result.Name, result.PriceCents, result.StockQuantity);
}
