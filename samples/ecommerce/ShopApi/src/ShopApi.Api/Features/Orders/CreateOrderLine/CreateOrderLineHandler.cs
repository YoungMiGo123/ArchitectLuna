using Mediator;
using Microsoft.EntityFrameworkCore;
using ShopApi.Common.Results;
using ShopApi.Persistence;
using ShopApi.Persistence.Entities;


namespace ShopApi.Features.Orders.CreateOrderLine;

public sealed class CreateOrderLineHandler : IRequestHandler<CreateOrderLineCommand, Result<CreateOrderLineResult>>
{

    private readonly ShopApiDbContext dbContext;

    public CreateOrderLineHandler(ShopApiDbContext dbContext)
    {
        this.dbContext = dbContext;
    }


    public async ValueTask<Result<CreateOrderLineResult>> Handle(CreateOrderLineCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new OrderLine
        {
            Id = Guid.NewGuid(),
            OrderId = message.OrderId,
            ProductId = message.ProductId,
            Quantity = message.Quantity,
            UnitPriceCents = message.UnitPriceCents,
        };
        dbContext.OrderLines.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateOrderLineResult>.Success(new CreateOrderLineResult(entity.Id));
        // </architect:region>
    }
}
