
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Categories.DeleteCategory;

public static class DeleteCategoryHandler
{
    public static async Task<Result<DeleteCategoryResult>> Handle(DeleteCategoryCommand message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Categories.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteCategoryResult>.Failure(Error.NotFound($"Category '{message.Id}' was not found."));
        }

        dbContext.Categories.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteCategoryResult>.Success(new DeleteCategoryResult(message.Id));
        // </architect:region>
    }
}
