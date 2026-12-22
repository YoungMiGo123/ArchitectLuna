using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Warehouses.CreateWarehouse;

public sealed class CreateWarehouseHandler : IRequestHandler<CreateWarehouseCommand, Result<CreateWarehouseResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public CreateWarehouseHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateWarehouseResult>> Handle(CreateWarehouseCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Warehouse
        {
            Id = Guid.NewGuid(),
            Code = message.Code,
            Name = message.Name,
            City = message.City,
        };
        dbContext.Warehouses.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateWarehouseResult>.Success(new CreateWarehouseResult(entity.Id));
        // </architect:region>
    }
}
