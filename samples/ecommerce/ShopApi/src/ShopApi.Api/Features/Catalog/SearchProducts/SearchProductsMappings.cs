
using ShopApi.Features.Catalog.SearchProducts.Contracts;


namespace ShopApi.Features.Catalog.SearchProducts;

public static class SearchProductsMappings
{


    public static SearchProductsResponse ToResponse(this SearchProductsResult result) =>
        new(result.Term, result.CategoryId);

}
