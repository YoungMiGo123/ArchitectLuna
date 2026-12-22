using InventoryService.Application.Common.Results;
using InventoryService.Application.Persistence;
using InventoryService.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;


namespace InventoryService.Application.Features.Warehouses.GetWarehouseById;

public sealed class GetWarehouseByIdHandler : IRequestHandler<GetWarehouseByIdQuery, Result<GetWarehouseByIdResult>>
{

    private readonly IInventoryServiceDbContext dbContext;

    public GetWarehouseByIdHandler(IInventoryServiceDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetWarehouseByIdResult>> Handle(GetWarehouseByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Warehouses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetWarehouseByIdResult>.Failure(Error.NotFound($"Warehouse '{message.Id}' was not found."));
        }

        return Result<GetWarehouseByIdResult>.Success(new GetWarehouseByIdResult(entity.Id, entity.Code, entity.Name, entity.City));
        // </architect:region>
    }
}
