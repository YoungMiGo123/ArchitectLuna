using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.DeleteOrder;

public sealed class DeleteOrderHandler : IRequestHandler<DeleteOrderCommand, Result<DeleteOrderResult>>
{

    private readonly ShopApiDbContext dbContext;

    public DeleteOrderHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteOrderResult>> Handle(DeleteOrderCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Orders.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteOrderResult>.Failure(Error.NotFound($"Order '{message.Id}' was not found."));
        }

        dbContext.Orders.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteOrderResult>.Success(new DeleteOrderResult(message.Id));
        // </architect:region>
    }
}
