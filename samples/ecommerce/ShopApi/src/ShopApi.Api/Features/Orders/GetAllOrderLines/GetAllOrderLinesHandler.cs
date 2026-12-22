using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.GetAllOrderLines;

public sealed class GetAllOrderLinesHandler : IRequestHandler<GetAllOrderLinesQuery, Result<PagedResult<GetAllOrderLinesResult>>>
{

    private readonly ShopApiDbContext dbContext;

    public GetAllOrderLinesHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllOrderLinesResult>>> Handle(GetAllOrderLinesQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.OrderLines.LongCountAsync(cancellationToken);
        var entities = await dbContext.OrderLines.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllOrderLinesResult(entity.Id, entity.OrderId, entity.ProductId, entity.Quantity, entity.UnitPriceCents)).ToList();
        return Result<PagedResult<GetAllOrderLinesResult>>.Success(new PagedResult<GetAllOrderLinesResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
