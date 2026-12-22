using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Stock.UpdateStockItem;

public sealed class UpdateStockItemHandler : IRequestHandler<UpdateStockItemCommand, Result<UpdateStockItemResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public UpdateStockItemHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateStockItemResult>> Handle(UpdateStockItemCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.StockItems.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateStockItemResult>.Failure(Error.NotFound($"StockItem '{message.Id}' was not found."));
        }

        entity.WarehouseId = message.WarehouseId;
        entity.Sku = message.Sku;
        entity.QuantityOnHand = message.QuantityOnHand;
        entity.ReorderLevel = message.ReorderLevel;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateStockItemResult>.Success(new UpdateStockItemResult(entity.Id));
        // </architect:region>
    }
}
