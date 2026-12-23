using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Sagas;
using Shop.Application.Persistence;
using Shop.Domain.Entities;
using Shop.Domain.Enums;

namespace Shop.Application.Features.Orders.Sagas.OrderFulfilment.Steps;

/// <summary>
/// Step 2: charges the order. A pretend payment gateway: amounts over 10,000.00 are declined (for
/// good), and amounts ending in 13 cents time out on the first try (retried: the spec gives 2x).
/// </summary>
public sealed class ChargePayment : ICompensatingSagaStep<OrderFulfilmentData>
{
    private readonly IShopDbContextFactory _dbContextFactory;

    public ChargePayment(IShopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task ExecuteAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        var order = context.Data;
        if (order.AmountCents > 1_000_000)
        {
            throw new SagaStepFailedException("The card was declined.");
        }

        if (order.AmountCents % 100 == 13 && context.Attempt == 1)
        {
            throw new HttpRequestException("The payment gateway timed out.");
        }

        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.OrderId == order.OrderId, cancellationToken);
        if (payment is null)
        {
            payment = new Payment { Id = Guid.CreateVersion7(), OrderId = order.OrderId, AmountCents = order.AmountCents };
            db.Payments.Add(payment);
            await db.SaveChangesAsync(cancellationToken);
        }

        order.PaymentId = payment.Id;
        order.Notes = [.. order.Notes, $"charged {order.AmountCents} cents on attempt {context.Attempt}"];
    }

    /// <summary>RefundPayment.</summary>
    public async Task CompensateAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.OrderId == context.Data.OrderId, cancellationToken);
        if (payment is { Status: PaymentStatus.Captured })
        {
            payment.Status = PaymentStatus.Refunded;
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
