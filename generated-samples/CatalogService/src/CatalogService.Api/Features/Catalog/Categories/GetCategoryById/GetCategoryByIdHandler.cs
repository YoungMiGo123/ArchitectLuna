using CatalogService.Common.Results;
using CatalogService.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace CatalogService.Features.Catalog.Categories.GetCategoryById;

[NonTransactional] // opens and saves its own short-lived context
public static class GetCategoryByIdHandler
{
    public static async Task<Result<GetCategoryByIdResult>> Handle(GetCategoryByIdQuery message, IDbContextFactory<CatalogServiceDbContext> dbContextFactory, CancellationToken cancellationToken)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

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
