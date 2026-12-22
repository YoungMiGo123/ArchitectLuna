using CatalogService.Features.Catalog.Products.GetAllProducts.Contracts;

namespace CatalogService.Features.Catalog.Products.GetAllProducts;

public static class GetAllProductsMappings
{
    public static GetAllProductsResponse ToResponse(this GetAllProductsResult result) =>
        new(result.Id, result.Sku, result.Name, result.PriceCents);
}
