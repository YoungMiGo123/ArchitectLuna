using CatalogService.Features.Catalog.Categories.GetAllCategories.Contracts;

namespace CatalogService.Features.Catalog.Categories.GetAllCategories;

public static class GetAllCategoriesMappings
{
    public static GetAllCategoriesResponse ToResponse(this GetAllCategoriesResult result) =>
        new(result.Id, result.Name, result.Slug);
}
