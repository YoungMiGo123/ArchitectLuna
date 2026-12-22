
using ShopApi.Features.Catalog.GetAllCategories.Contracts;


namespace ShopApi.Features.Catalog.GetAllCategories;

public static class GetAllCategoriesMappings
{


    public static GetAllCategoriesResponse ToResponse(this GetAllCategoriesResult result) =>
        new(result.Id, result.Name, result.Slug, result.ParentCategoryId);

}
