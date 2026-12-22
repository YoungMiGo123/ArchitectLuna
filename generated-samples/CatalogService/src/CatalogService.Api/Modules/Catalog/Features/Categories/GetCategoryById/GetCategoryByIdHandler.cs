
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Categories.GetCategoryById;

public static class GetCategoryByIdHandler
{
    public static async Task<Result<GetCategoryByIdResult>> Handle(GetCategoryByIdQuery message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetCategoryByIdResult>.Failure(Error.NotFound($"Category '{message.Id}' was not found."));
        }

        return Result<GetCategoryByIdResult>.Success(new GetCategoryByIdResult(entity.Id, entity.Name, entity.Slug));
        // </architect:region>
    }
}
