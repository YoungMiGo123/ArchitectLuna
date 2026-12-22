using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Warehouses.DeleteWarehouse;

public sealed class DeleteWarehouseHandler : IRequestHandler<DeleteWarehouseCommand, Result<DeleteWarehouseResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public DeleteWarehouseHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteWarehouseResult>> Handle(DeleteWarehouseCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Warehouses.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteWarehouseResult>.Failure(Error.NotFound($"Warehouse '{message.Id}' was not found."));
        }

        dbContext.Warehouses.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteWarehouseResult>.Success(new DeleteWarehouseResult(message.Id));
        // </architect:region>
    }
}
