using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Customers.GetCustomerById;

public sealed class GetCustomerByIdHandler : IRequestHandler<GetCustomerByIdQuery, Result<GetCustomerByIdResult>>
{

    private readonly ShopApiDbContext dbContext;

    public GetCustomerByIdHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetCustomerByIdResult>> Handle(GetCustomerByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetCustomerByIdResult>.Failure(Error.NotFound($"Customer '{message.Id}' was not found."));
        }

        return Result<GetCustomerByIdResult>.Success(new GetCustomerByIdResult(entity.Id, entity.FullName, entity.Email, entity.MarketingOptIn));
        // </architect:region>
    }
}
