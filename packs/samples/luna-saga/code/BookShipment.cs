using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Sagas;
using Shop.Application.Persistence;
using Shop.Domain.Entities;
using Shop.Domain.Enums;

namespace Shop.Application.Features.Orders.Sagas.OrderFulfilment.Steps;

/// <summary>
/// Step 3: books the shipment. Nobody ships to ZZ (fails for good). The "manual" carrier confirms by
/// hand: the step waits until a file named &lt;order id&gt;.confirmed appears in SHOP_CARRIER_HOLD_DIR,
/// for at most the step's timeout (20s in the spec).
/// </summary>
public sealed class BookShipment : ICompensatingSagaStep<OrderFulfilmentData>
{
    private readonly IShopDbContextFactory _dbContextFactory;

    public BookShipment(IShopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task ExecuteAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        var order = context.Data;
        if (order.ShipTo == "ZZ")
        {
            throw new SagaStepFailedException("No carrier ships to ZZ.");
        }

        if (order.Carrier == "manual")
        {
            var holds = Environment.GetEnvironmentVariable("SHOP_CARRIER_HOLD_DIR") ?? Path.Combine(Path.GetTempPath(), "shop-carrier");
            var confirmation = Path.Combine(holds, $"{order.OrderId}.confirmed");
            while (!File.Exists(confirmation))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250), cancellationToken);
            }
        }

        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var shipment = await db.Shipments.FirstOrDefaultAsync(s => s.OrderId == order.OrderId, cancellationToken);
        if (shipment is null)
        {
            shipment = new Shipment { Id = Guid.CreateVersion7(), OrderId = order.OrderId, Carrier = order.Carrier };
            db.Shipments.Add(shipment);
            await db.SaveChangesAsync(cancellationToken);
        }

        order.ShipmentId = shipment.Id;
    }

    /// <summary>CancelShipment.</summary>
    public async Task CompensateAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var shipment = await db.Shipments.FirstOrDefaultAsync(s => s.OrderId == context.Data.OrderId, cancellationToken);
        if (shipment is { Status: ShipmentStatus.Booked })
        {
            shipment.Status = ShipmentStatus.Cancelled;
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
