
using CatalogService.Common.Results;
using CatalogService.Persistence;
using CatalogService.Persistence.Modules.Catalog.Entities;
using Microsoft.EntityFrameworkCore;


namespace CatalogService.Modules.Catalog.Features.Products.GetAllProducts;

public static class GetAllProductsHandler
{
    public static async Task<Result<PagedResult<GetAllProductsResult>>> Handle(GetAllProductsQuery message, CatalogServiceDbContext dbContext, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Products.LongCountAsync(cancellationToken);
        var entities = await dbContext.Products.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllProductsResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents)).ToList();
        return Result<PagedResult<GetAllProductsResult>>.Success(new PagedResult<GetAllProductsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
