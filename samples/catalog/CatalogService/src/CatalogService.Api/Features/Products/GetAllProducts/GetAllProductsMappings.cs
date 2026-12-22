
using CatalogService.Features.Products.GetAllProducts.Contracts;


namespace CatalogService.Features.Products.GetAllProducts;

public static class GetAllProductsMappings
{


    public static GetAllProductsResponse ToResponse(this GetAllProductsResult result) =>
        new(result.Id, result.Sku, result.Name, result.PriceCents);

}
