
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Categories.GetAllCategories;

public static class GetAllCategoriesHandler
{
    public static async Task<Result<PagedResult<GetAllCategoriesResult>>> Handle(GetAllCategoriesQuery message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Categories.LongCountAsync(cancellationToken);
        var entities = await dbContext.Categories.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllCategoriesResult(entity.Id, entity.Name, entity.Slug)).ToList();
        return Result<PagedResult<GetAllCategoriesResult>>.Success(new PagedResult<GetAllCategoriesResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
