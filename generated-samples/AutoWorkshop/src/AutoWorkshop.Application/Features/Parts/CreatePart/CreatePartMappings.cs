using AutoWorkshop.Application.Features.Parts.CreatePart.Contracts;

namespace AutoWorkshop.Application.Features.Parts.CreatePart;

public static class CreatePartMappings
{
    public static CreatePartCommand ToCommand(this CreatePartRequest request) =>
        new(request.Sku, request.Name, request.PriceCents, request.StockQuantity);

    public static CreatePartResponse ToResponse(this CreatePartResult result) =>
        new(result.Id);
}
