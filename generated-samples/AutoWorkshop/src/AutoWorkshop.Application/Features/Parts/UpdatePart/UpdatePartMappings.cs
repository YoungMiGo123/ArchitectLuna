using AutoWorkshop.Application.Features.Parts.UpdatePart.Contracts;

namespace AutoWorkshop.Application.Features.Parts.UpdatePart;

public static class UpdatePartMappings
{
    public static UpdatePartCommand ToCommand(this UpdatePartRequest request, Guid id) =>
        new(id, request.Sku, request.Name, request.PriceCents, request.StockQuantity);

    public static UpdatePartResponse ToResponse(this UpdatePartResult result) =>
        new(result.Id);
}
