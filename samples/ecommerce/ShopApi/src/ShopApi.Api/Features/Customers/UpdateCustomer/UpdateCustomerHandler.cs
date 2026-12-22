using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler : IRequestHandler<UpdateCustomerCommand, Result<UpdateCustomerResult>>
{

    private readonly ShopApiDbContext dbContext;

    public UpdateCustomerHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<UpdateCustomerResult>> Handle(UpdateCustomerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Customers.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateCustomerResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        entity.FullName = message.FullName;
        entity.Email = message.Email;
        entity.MarketingOptIn = message.MarketingOptIn;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateCustomerResult>.Success(new UpdateCustomerResult(entity.Id));
        // </architect:region>
    }
}
