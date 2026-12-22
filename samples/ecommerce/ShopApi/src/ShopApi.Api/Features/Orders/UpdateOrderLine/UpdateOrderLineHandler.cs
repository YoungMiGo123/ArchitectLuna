using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.UpdateOrderLine;

public sealed class UpdateOrderLineHandler : IRequestHandler<UpdateOrderLineCommand, Result<UpdateOrderLineResult>>
{

    private readonly ShopApiDbContext dbContext;

    public UpdateOrderLineHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateOrderLineResult>> Handle(UpdateOrderLineCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.OrderLines.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateOrderLineResult>.Failure(Error.NotFound($"OrderLine '{message.Id}' was not found."));
        }

        entity.OrderId = message.OrderId;
        entity.ProductId = message.ProductId;
        entity.Quantity = message.Quantity;
        entity.UnitPriceCents = message.UnitPriceCents;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateOrderLineResult>.Success(new UpdateOrderLineResult(entity.Id));
        // </architect:region>
    }
}
