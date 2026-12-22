using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.GetAllOrders;

public sealed class GetAllOrdersHandler : IRequestHandler<GetAllOrdersQuery, Result<PagedResult<GetAllOrdersResult>>>
{

    private readonly ShopApiDbContext dbContext;

    public GetAllOrdersHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllOrdersResult>>> Handle(GetAllOrdersQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Orders.LongCountAsync(cancellationToken);
        var entities = await dbContext.Orders.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllOrdersResult(entity.Id, entity.CustomerId, entity.Status, entity.PlacedAt, entity.TotalCents, entity.Currency)).ToList();
        return Result<PagedResult<GetAllOrdersResult>>.Success(new PagedResult<GetAllOrdersResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
