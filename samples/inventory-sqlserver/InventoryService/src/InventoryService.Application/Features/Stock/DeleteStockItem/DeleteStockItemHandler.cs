using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Stock.DeleteStockItem;

public sealed class DeleteStockItemHandler : IRequestHandler<DeleteStockItemCommand, Result<DeleteStockItemResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public DeleteStockItemHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteStockItemResult>> Handle(DeleteStockItemCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.StockItems.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteStockItemResult>.Failure(Error.NotFound($"StockItem '{message.Id}' was not found."));
        }

        dbContext.StockItems.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteStockItemResult>.Success(new DeleteStockItemResult(message.Id));
        // </architect:region>
    }
}
