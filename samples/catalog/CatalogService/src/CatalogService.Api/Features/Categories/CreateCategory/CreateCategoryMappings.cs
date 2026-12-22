
using CatalogService.Features.Categories.CreateCategory.Contracts;


namespace CatalogService.Features.Categories.CreateCategory;

public static class CreateCategoryMappings
{

    public static CreateCategoryCommand ToCommand(this CreateCategoryRequest request) =>
        new(request.Name, request.Slug);



    public static CreateCategoryResponse ToResponse(this CreateCategoryResult result) =>
        new(result.Id);

}
