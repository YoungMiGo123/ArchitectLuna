
using ShopApi.Features.Catalog.UpdateCategory.Contracts;


namespace ShopApi.Features.Catalog.UpdateCategory;

public static class UpdateCategoryMappings
{

    public static UpdateCategoryCommand ToCommand(this UpdateCategoryRequest request, Guid id) =>
        new(id, request.Name, request.Slug, request.ParentCategoryId);



    public static UpdateCategoryResponse ToResponse(this UpdateCategoryResult result) =>
        new(result.Id);

}
