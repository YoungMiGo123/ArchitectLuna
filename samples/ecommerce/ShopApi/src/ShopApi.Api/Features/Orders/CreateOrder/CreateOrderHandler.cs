using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.CreateOrder;

public sealed class CreateOrderHandler : IRequestHandler<CreateOrderCommand, Result<CreateOrderResult>>
{

    private readonly ShopApiDbContext dbContext;

    public CreateOrderHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateOrderResult>> Handle(CreateOrderCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = message.CustomerId,
            Status = message.Status,
            PlacedAt = message.PlacedAt,
            TotalCents = message.TotalCents,
            Currency = message.Currency,
        };
        dbContext.Orders.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateOrderResult>.Success(new CreateOrderResult(entity.Id));
        // </architect:region>
    }
}
