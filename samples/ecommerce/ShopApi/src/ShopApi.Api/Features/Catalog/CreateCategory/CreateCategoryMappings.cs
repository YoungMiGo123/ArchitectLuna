
using ShopApi.Features.Catalog.CreateCategory.Contracts;


namespace ShopApi.Features.Catalog.CreateCategory;

public static class CreateCategoryMappings
{

    public static CreateCategoryCommand ToCommand(this CreateCategoryRequest request) =>
        new(request.Name, request.Slug, request.ParentCategoryId);



    public static CreateCategoryResponse ToResponse(this CreateCategoryResult result) =>
        new(result.Id);

}
