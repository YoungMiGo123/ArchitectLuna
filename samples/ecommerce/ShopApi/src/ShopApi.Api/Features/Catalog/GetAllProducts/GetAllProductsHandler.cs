using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.GetAllProducts;

public sealed class GetAllProductsHandler : IRequestHandler<GetAllProductsQuery, Result<PagedResult<GetAllProductsResult>>>
{

    private readonly ShopApiDbContext dbContext;

    public GetAllProductsHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllProductsResult>>> Handle(GetAllProductsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Products.LongCountAsync(cancellationToken);
        var entities = await dbContext.Products.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllProductsResult(entity.Id, entity.Sku, entity.Name, entity.Description, entity.PriceCents, entity.Currency, entity.IsPublished)).ToList();
        return Result<PagedResult<GetAllProductsResult>>.Success(new PagedResult<GetAllProductsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
