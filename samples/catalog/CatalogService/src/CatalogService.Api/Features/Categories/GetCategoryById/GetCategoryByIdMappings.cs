
using CatalogService.Features.Categories.GetCategoryById.Contracts;


namespace CatalogService.Features.Categories.GetCategoryById;

public static class GetCategoryByIdMappings
{


    public static GetCategoryByIdResponse ToResponse(this GetCategoryByIdResult result) =>
        new(result.Id, result.Name, result.Slug);

}
