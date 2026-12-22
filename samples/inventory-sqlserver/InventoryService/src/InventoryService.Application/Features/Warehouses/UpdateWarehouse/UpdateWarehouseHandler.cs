using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Warehouses.UpdateWarehouse;

public sealed class UpdateWarehouseHandler : IRequestHandler<UpdateWarehouseCommand, Result<UpdateWarehouseResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public UpdateWarehouseHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateWarehouseResult>> Handle(UpdateWarehouseCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Warehouses.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateWarehouseResult>.Failure(Error.NotFound($"Warehouse '{message.Id}' was not found."));
        }

        entity.Code = message.Code;
        entity.Name = message.Name;
        entity.City = message.City;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateWarehouseResult>.Success(new UpdateWarehouseResult(entity.Id));
        // </architect:region>
    }
}
