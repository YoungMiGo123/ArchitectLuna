        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerId = message.CustomerId,
            Sku = message.Sku,
            Quantity = message.Quantity,
            AmountCents = message.AmountCents,
            ShipTo = message.ShipTo,
        };
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);

        var data = new OrderFulfilmentData
        {
            OrderId = order.Id,
            Sku = order.Sku,
            Quantity = order.Quantity,
            AmountCents = order.AmountCents,
            ShipTo = order.ShipTo,
            Carrier = message.Carrier,
        };

        // The saga's id is the order's: a retried request can't fulfil one order twice.
        var options = new SagaStartOptions
        {
            SagaId = order.Id,
            Timeout = message.ShipWithinSeconds is { } seconds ? TimeSpan.FromSeconds(seconds) : null,
        };
        var saga = message.WaitForFulfilment
            ? await _orderFulfilmentSaga.RunAsync(data, options, cancellationToken)
            : await _orderFulfilmentSaga.StartAsync(data, options, cancellationToken);
        return Result<PlaceOrderResult>.Success(new PlaceOrderResult(order.Id, saga.Id, saga.Status.ToString()));
