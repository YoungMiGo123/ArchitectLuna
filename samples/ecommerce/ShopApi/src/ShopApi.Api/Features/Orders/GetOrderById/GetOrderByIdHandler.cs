using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.GetOrderById;

public sealed class GetOrderByIdHandler : IRequestHandler<GetOrderByIdQuery, Result<GetOrderByIdResult>>
{

    private readonly ShopApiDbContext dbContext;

    public GetOrderByIdHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetOrderByIdResult>> Handle(GetOrderByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.Orders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetOrderByIdResult>.Failure(Error.NotFound($"Order '{message.Id}' was not found."));
        }

        return Result<GetOrderByIdResult>.Success(new GetOrderByIdResult(entity.Id, entity.CustomerId, entity.Status, entity.PlacedAt, entity.TotalCents, entity.Currency));
        // </architect:region>
    }
}
