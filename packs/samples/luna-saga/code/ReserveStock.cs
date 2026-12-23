using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Sagas;
using Shop.Application.Persistence;
using Shop.Domain.Entities;
using Shop.Domain.Enums;

namespace Shop.Application.Features.Orders.Sagas.OrderFulfilment.Steps;

/// <summary>
/// Step 1: takes the order's quantity off the product's stock and records the reservation, in one
/// save. A reservation that already exists (a re-run after a crash) is left as it is.
/// </summary>
public sealed class ReserveStock : ICompensatingSagaStep<OrderFulfilmentData>
{
    private readonly IShopDbContextFactory _dbContextFactory;

    public ReserveStock(IShopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task ExecuteAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        var order = context.Data;
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        if (await db.StockReservations.AnyAsync(reservation => reservation.OrderId == order.OrderId, cancellationToken))
        {
            return;
        }

        var product = await db.Products.FirstOrDefaultAsync(p => p.Sku == order.Sku, cancellationToken)
            ?? throw new SagaStepFailedException($"There is no product {order.Sku}.");
        if (product.Available < order.Quantity)
        {
            throw new SagaStepFailedException($"Only {product.Available} of {order.Sku} left; the order wants {order.Quantity}.");
        }

        product.Available -= order.Quantity;
        db.StockReservations.Add(new StockReservation { Id = Guid.CreateVersion7(), OrderId = order.OrderId, Sku = order.Sku, Quantity = order.Quantity });
        await db.SaveChangesAsync(cancellationToken);
        order.Notes = [.. order.Notes, $"reserved {order.Quantity} x {order.Sku}"];
    }

    /// <summary>ReleaseStock: puts the stock back and cancels the order (the last compensation to run).</summary>
    public async Task CompensateAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        var order = context.Data;
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var reservation = await db.StockReservations.FirstOrDefaultAsync(r => r.OrderId == order.OrderId && !r.Released, cancellationToken);
        if (reservation is not null)
        {
            var product = await db.Products.FirstAsync(p => p.Sku == reservation.Sku, cancellationToken);
            product.Available += reservation.Quantity;
            reservation.Released = true;
        }

        if (await db.Orders.FirstOrDefaultAsync(o => o.Id == order.OrderId, cancellationToken) is { } placed)
        {
            placed.Status = OrderStatus.Cancelled;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
