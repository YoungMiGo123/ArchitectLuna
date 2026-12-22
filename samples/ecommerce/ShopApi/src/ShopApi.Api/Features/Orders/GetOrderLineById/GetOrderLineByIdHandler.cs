using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.GetOrderLineById;

public sealed class GetOrderLineByIdHandler : IRequestHandler<GetOrderLineByIdQuery, Result<GetOrderLineByIdResult>>
{

    private readonly ShopApiDbContext dbContext;

    public GetOrderLineByIdHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<GetOrderLineByIdResult>> Handle(GetOrderLineByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await dbContext.OrderLines.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetOrderLineByIdResult>.Failure(Error.NotFound($"OrderLine '{message.Id}' was not found."));
        }

        return Result<GetOrderLineByIdResult>.Success(new GetOrderLineByIdResult(entity.Id, entity.OrderId, entity.ProductId, entity.Quantity, entity.UnitPriceCents));
        // </architect:region>
    }
}
