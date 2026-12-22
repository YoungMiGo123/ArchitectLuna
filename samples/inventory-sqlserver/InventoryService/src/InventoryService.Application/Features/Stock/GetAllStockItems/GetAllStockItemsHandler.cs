using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Stock.GetAllStockItems;

public sealed class GetAllStockItemsHandler : IRequestHandler<GetAllStockItemsQuery, Result<PagedResult<GetAllStockItemsResult>>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public GetAllStockItemsHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllStockItemsResult>>> Handle(GetAllStockItemsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.StockItems.LongCountAsync(cancellationToken);
        var entities = await dbContext.StockItems.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllStockItemsResult(entity.Id, entity.WarehouseId, entity.Sku, entity.QuantityOnHand, entity.ReorderLevel)).ToList();
        return Result<PagedResult<GetAllStockItemsResult>>.Success(new PagedResult<GetAllStockItemsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
