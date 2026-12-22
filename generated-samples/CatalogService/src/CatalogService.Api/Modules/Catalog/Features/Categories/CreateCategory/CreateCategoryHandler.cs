
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Categories.CreateCategory;

public static class CreateCategoryHandler
{
    public static async Task<Result<CreateCategoryResult>> Handle(CreateCategoryCommand message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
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
