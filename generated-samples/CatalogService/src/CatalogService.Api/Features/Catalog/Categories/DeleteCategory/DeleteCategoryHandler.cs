using CatalogService.Common.Results;
using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Categories.DeleteCategory;

[NonTransactional] // opens and saves its own short-lived context
public static class DeleteCategoryHandler
{
    public static async Task<Result<DeleteCategoryResult>> Handle(DeleteCategoryCommand message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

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
