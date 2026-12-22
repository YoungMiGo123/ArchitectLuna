using CatalogService.Common.Results;
using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Categories.UpdateCategory;

[NonTransactional] // opens and saves its own short-lived context
public static class UpdateCategoryHandler
{
    public static async Task<Result<UpdateCategoryResult>> Handle(UpdateCategoryCommand message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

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
