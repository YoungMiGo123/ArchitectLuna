using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Warehouses.GetAllWarehouses;

public sealed class GetAllWarehousesHandler : IRequestHandler<GetAllWarehousesQuery, Result<PagedResult<GetAllWarehousesResult>>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public GetAllWarehousesHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<PagedResult<GetAllWarehousesResult>>> Handle(GetAllWarehousesQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Warehouses.LongCountAsync(cancellationToken);
        var entities = await dbContext.Warehouses.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllWarehousesResult(entity.Id, entity.Code, entity.Name, entity.City)).ToList();
        return Result<PagedResult<GetAllWarehousesResult>>.Success(new PagedResult<GetAllWarehousesResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
