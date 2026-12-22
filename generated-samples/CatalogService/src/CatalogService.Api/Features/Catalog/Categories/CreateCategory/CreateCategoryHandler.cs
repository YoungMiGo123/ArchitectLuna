using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Categories.CreateCategory;

[NonTransactional] // opens and saves its own short-lived context
public static class CreateCategoryHandler
{
    public static async Task<Result<CreateCategoryResult>> Handle(CreateCategoryCommand message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = new Category
        {
            Id = Guid.NewGuid(),
            Name = message.Name,
            Slug = message.Slug,
        };
        dbContext.Categories.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateCategoryResult>.Success(new CreateCategoryResult(entity.Id));
        // </architect:region>
    }
}
