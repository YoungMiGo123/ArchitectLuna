
using CatalogService.Modules.Catalog.Features.Categories.GetAllCategories.Contracts;


namespace CatalogService.Modules.Catalog.Features.Categories.GetAllCategories;

public static class GetAllCategoriesMappings
{


    public static GetAllCategoriesResponse ToResponse(this GetAllCategoriesResult result) =>
        new(result.Id, result.Name, result.Slug);

}
