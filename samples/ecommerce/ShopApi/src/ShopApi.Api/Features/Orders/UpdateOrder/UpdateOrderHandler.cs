using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.UpdateOrder;

public sealed class UpdateOrderHandler : IRequestHandler<UpdateOrderCommand, Result<UpdateOrderResult>>
{

    private readonly ShopApiDbContext dbContext;

    public UpdateOrderHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateOrderResult>> Handle(UpdateOrderCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Orders.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateOrderResult>.Failure(Error.NotFound($"Order '{message.Id}' was not found."));
        }

        entity.CustomerId = message.CustomerId;
        entity.Status = message.Status;
        entity.PlacedAt = message.PlacedAt;
        entity.TotalCents = message.TotalCents;
        entity.Currency = message.Currency;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateOrderResult>.Success(new UpdateOrderResult(entity.Id));
        // </architect:region>
    }
}
