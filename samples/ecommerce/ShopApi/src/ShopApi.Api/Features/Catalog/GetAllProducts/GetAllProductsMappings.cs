
using ShopApi.Features.Catalog.GetAllProducts.Contracts;


namespace ShopApi.Features.Catalog.GetAllProducts;

public static class GetAllProductsMappings
{


    public static GetAllProductsResponse ToResponse(this GetAllProductsResult result) =>
        new(result.Id, result.Sku, result.Name, result.Description, result.PriceCents, result.Currency, result.IsPublished);

}
