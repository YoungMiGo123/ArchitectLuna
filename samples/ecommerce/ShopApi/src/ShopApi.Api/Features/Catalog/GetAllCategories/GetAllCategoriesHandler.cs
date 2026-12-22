using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Catalog.GetAllCategories;

public sealed class GetAllCategoriesHandler : IRequestHandler<GetAllCategoriesQuery, Result<PagedResult<GetAllCategoriesResult>>>
{

    private readonly ShopApiDbContext dbContext;

    public GetAllCategoriesHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllCategoriesResult>>> Handle(GetAllCategoriesQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Categories.LongCountAsync(cancellationToken);
        var entities = await dbContext.Categories.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllCategoriesResult(entity.Id, entity.Name, entity.Slug, entity.ParentCategoryId)).ToList();
        return Result<PagedResult<GetAllCategoriesResult>>.Success(new PagedResult<GetAllCategoriesResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
