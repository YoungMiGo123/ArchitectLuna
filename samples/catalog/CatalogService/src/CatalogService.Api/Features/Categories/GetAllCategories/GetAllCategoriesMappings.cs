
using CatalogService.Features.Categories.GetAllCategories.Contracts;


namespace CatalogService.Features.Categories.GetAllCategories;

public static class GetAllCategoriesMappings
{


    public static GetAllCategoriesResponse ToResponse(this GetAllCategoriesResult result) =>
        new(result.Id, result.Name, result.Slug);

}
