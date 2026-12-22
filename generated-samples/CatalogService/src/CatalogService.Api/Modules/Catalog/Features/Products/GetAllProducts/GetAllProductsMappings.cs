
using CatalogService.Modules.Catalog.Features.Products.GetAllProducts.Contracts;


namespace CatalogService.Modules.Catalog.Features.Products.GetAllProducts;

public static class GetAllProductsMappings
{


    public static GetAllProductsResponse ToResponse(this GetAllProductsResult result) =>
        new(result.Id, result.Sku, result.Name, result.PriceCents);

}
