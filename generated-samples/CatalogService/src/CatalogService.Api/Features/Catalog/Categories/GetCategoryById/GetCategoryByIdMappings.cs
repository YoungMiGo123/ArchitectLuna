using CatalogService.Features.Catalog.Categories.GetCategoryById.Contracts;

namespace CatalogService.Features.Catalog.Categories.GetCategoryById;

public static class GetCategoryByIdMappings
{
    public static GetCategoryByIdResponse ToResponse(this GetCategoryByIdResult result) =>
        new(result.Id, result.Name, result.Slug);
}
