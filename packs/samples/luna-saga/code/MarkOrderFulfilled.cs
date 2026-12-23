using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Sagas;
using Shop.Application.Persistence;
using Shop.Domain.Enums;

namespace Shop.Application.Features.Orders.Sagas.OrderFulfilment.Steps;

/// <summary>Step 4: the order is fulfilled. Nothing to undo: it is the last step.</summary>
public sealed class MarkOrderFulfilled : ISagaStep<OrderFulfilmentData>
{
    private readonly IShopDbContextFactory _dbContextFactory;

    public MarkOrderFulfilled(IShopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task ExecuteAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var order = await db.Orders.FirstAsync(o => o.Id == context.Data.OrderId, cancellationToken);
        order.Status = OrderStatus.Fulfilled;
        await db.SaveChangesAsync(cancellationToken);
    }
}
