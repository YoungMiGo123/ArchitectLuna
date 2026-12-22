
using ShopApi.Features.Catalog.GetCategoryById.Contracts;


namespace ShopApi.Features.Catalog.GetCategoryById;

public static class GetCategoryByIdMappings
{


    public static GetCategoryByIdResponse ToResponse(this GetCategoryByIdResult result) =>
        new(result.Id, result.Name, result.Slug, result.ParentCategoryId);

}
