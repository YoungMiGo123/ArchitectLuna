using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.DeleteOrderLine;

public sealed class DeleteOrderLineHandler : IRequestHandler<DeleteOrderLineCommand, Result<DeleteOrderLineResult>>
{

    private readonly ShopApiDbContext dbContext;

    public DeleteOrderLineHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteOrderLineResult>> Handle(DeleteOrderLineCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.OrderLines.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteOrderLineResult>.Failure(Error.NotFound($"OrderLine '{message.Id}' was not found."));
        }

        dbContext.OrderLines.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteOrderLineResult>.Success(new DeleteOrderLineResult(message.Id));
        // </architect:region>
    }
}
