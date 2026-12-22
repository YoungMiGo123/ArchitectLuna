
using CatalogService.Modules.Catalog.Features.Products.GetProductById.Contracts;


namespace CatalogService.Modules.Catalog.Features.Products.GetProductById;

public static class GetProductByIdMappings
{


    public static GetProductByIdResponse ToResponse(this GetProductByIdResult result) =>
        new(result.Id, result.Sku, result.Name, result.PriceCents);

}
