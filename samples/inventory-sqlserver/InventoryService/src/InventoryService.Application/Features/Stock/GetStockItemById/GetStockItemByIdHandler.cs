using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Stock.GetStockItemById;

public sealed class GetStockItemByIdHandler : IRequestHandler<GetStockItemByIdQuery, Result<GetStockItemByIdResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public GetStockItemByIdHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetStockItemByIdResult>> Handle(GetStockItemByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.StockItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetStockItemByIdResult>.Failure(Error.NotFound($"StockItem '{message.Id}' was not found."));
        }

        return Result<GetStockItemByIdResult>.Success(new GetStockItemByIdResult(entity.Id, entity.WarehouseId, entity.Sku, entity.QuantityOnHand, entity.ReorderLevel));
        // </architect:region>
    }
}
