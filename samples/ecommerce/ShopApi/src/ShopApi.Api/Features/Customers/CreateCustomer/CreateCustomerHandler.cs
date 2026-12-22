using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Customers.CreateCustomer;

public sealed class CreateCustomerHandler : IRequestHandler<CreateCustomerCommand, Result<CreateCustomerResult>>
{

    private readonly ShopApiDbContext dbContext;

    public CreateCustomerHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateCustomerResult>> Handle(CreateCustomerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Customer
        {
            Id = Guid.NewGuid(),
            FullName = message.FullName,
            Email = message.Email,
            MarketingOptIn = message.MarketingOptIn,
        };
        dbContext.Customers.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateCustomerResult>.Success(new CreateCustomerResult(entity.Id));
        // </architect:region>
    }
}
