using CatalogService.Features.Catalog.Categories.UpdateCategory.Contracts;

namespace CatalogService.Features.Catalog.Categories.UpdateCategory;

public static class UpdateCategoryMappings
{
    public static UpdateCategoryCommand ToCommand(this UpdateCategoryRequest request, Guid id) =>
        new(id, request.Name, request.Slug);

    public static UpdateCategoryResponse ToResponse(this UpdateCategoryResult result) =>
        new(result.Id);
}
