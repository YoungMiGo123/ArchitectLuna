
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Categories.UpdateCategory;

public static class UpdateCategoryHandler
{
    public static async Task<Result<UpdateCategoryResult>> Handle(UpdateCategoryCommand message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Categories.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateCategoryResult>.Failure(Error.NotFound($"Category '{message.Id}' was not found."));
        }

        entity.Name = message.Name;
        entity.Slug = message.Slug;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateCategoryResult>.Success(new UpdateCategoryResult(entity.Id));
        // </architect:region>
    }
}
