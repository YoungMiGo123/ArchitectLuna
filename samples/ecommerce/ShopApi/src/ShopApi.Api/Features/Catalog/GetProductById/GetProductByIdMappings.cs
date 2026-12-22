
using ShopApi.Features.Catalog.GetProductById.Contracts;


namespace ShopApi.Features.Catalog.GetProductById;

public static class GetProductByIdMappings
{


    public static GetProductByIdResponse ToResponse(this GetProductByIdResult result) =>
        new(result.Id, result.Sku, result.Name, result.Description, result.PriceCents, result.Currency, result.IsPublished);

}
