using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Stock.CreateStockItem;

public sealed class CreateStockItemHandler : IRequestHandler<CreateStockItemCommand, Result<CreateStockItemResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public CreateStockItemHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateStockItemResult>> Handle(CreateStockItemCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new StockItem
        {
            Id = Guid.NewGuid(),
            WarehouseId = message.WarehouseId,
            Sku = message.Sku,
            QuantityOnHand = message.QuantityOnHand,
            ReorderLevel = message.ReorderLevel,
        };
        dbContext.StockItems.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateStockItemResult>.Success(new CreateStockItemResult(entity.Id));
        // </architect:region>
    }
}
