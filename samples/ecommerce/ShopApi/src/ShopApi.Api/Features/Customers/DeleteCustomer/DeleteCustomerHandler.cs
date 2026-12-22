using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Customers.DeleteCustomer;

public sealed class DeleteCustomerHandler : IRequestHandler<DeleteCustomerCommand, Result<DeleteCustomerResult>>
{

    private readonly ShopApiDbContext dbContext;

    public DeleteCustomerHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<DeleteCustomerResult>> Handle(DeleteCustomerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Customers.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteCustomerResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        dbContext.Customers.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteCustomerResult>.Success(new DeleteCustomerResult(message.Id));
        // </architect:region>
    }
}
