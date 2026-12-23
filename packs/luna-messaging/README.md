# luna-messaging: transactional outbox and idempotent inbox

A pack for [ArchitectLuna](../../docs/packs.md) that lets a service tell other services what happened,
reliably, and take in what they tell it, exactly once.

- **Outbox.** A command adds an integration event to the outbox in the same DbContext as its own
  changes, so one `SaveChangesAsync` stores both in one transaction: the order and its `OrderPlaced`
  are saved together or not at all. A background dispatcher delivers stored events in order, retries
  with backoff, marks them sent, survives restarts and is safe with several Api instances.
- **Inbox.** An inbound endpoint records each message's id and runs its consumer in one transaction,
  so a message delivered twice is acknowledged twice and processed once.
- **Transport.** By default the dispatcher POSTs each message to the receiving service's inbox
  endpoint (webhook style, HMAC-signed), so two services can talk with no broker. A broker plugs in
  behind one interface.

Use it when a change in one service must reach another service and losing or doubling it is not
acceptable: orders → fulfilment, payments → ledger, sign-ups → e-mail. For calls that need an answer
now, call the other service directly instead.

Needs EF Core: `persistence: efcore-postgres` or `efcore-sqlserver` (the tables live in the service's
own database). Works with both adapters (`mediator`, `wolverine`), both architectures
(`clean-architecture`, `vertical-slice`) and both API styles (`minimal-api`, `controllers`).

## Switch it on

```yaml
packs:
  - source: ../packs/luna-messaging        # a folder; or git+https://..., nuget:..., https://...zip (docs/packs.md)
    options:
      inboxRoute: messages/inbox           # the default: POST /api/v1/messages/inbox
```

## Spec keys

| Key | On | What |
|---|---|---|
| `luna-messaging/events` | feature | The integration events the feature publishes: `name`, `fields` (each `Name: Type`), optional `type` (the wire name, default the name) and `description`. |
| `luna-messaging/publishes` | command | The events (by name, declared on any feature) this command publishes. The handler gets the outbox. |
| `luna-messaging/consumes` | feature | The messages the feature consumes: `message` (the record), `consumer` (the class that runs), `fields`, optional `type` and `description`. |

```yaml
features:
  - name: Orders
    entities:
      - name: Order
        fields:
          - { name: Reference, type: string, unique: true }
          - CustomerId: Guid
          - TotalCents: long
    luna-messaging/events:
      - name: OrderPlaced
        type: orders.order-placed.v1          # what receivers route on; version it
        description: A customer placed an order.
        fields: [OrderId: Guid, Reference: string, CustomerId: Guid, TotalCents: long]
    commands:
      - name: PlaceOrder
        kind: create
        luna-messaging/publishes: [OrderPlaced]
        fields: [Reference: string, CustomerId: Guid, TotalCents: long]

  - name: Fulfilment                           # usually another service; any feature can consume
    entities:
      - name: Shipment
        fields: [OrderId: Guid, Reference: string, Status: string]
    luna-messaging/consumes:
      - message: OrderPlaced
        type: orders.order-placed.v1
        consumer: CreateShipment
        fields: [OrderId: Guid, Reference: string, CustomerId: Guid]   # only what it needs
```

Then write the handler body and the consumer:

```csharp
// PlaceOrderHandler, handler-body region (Mediator; with Wolverine the services are outbox, dbContextFactory)
await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
var order = new Order { Id = Guid.NewGuid(), Reference = message.Reference, CustomerId = message.CustomerId, TotalCents = message.TotalCents };
dbContext.Orders.Add(order);
_outbox.Add(dbContext, new OrderPlaced(order.Id, order.Reference, order.CustomerId, order.TotalCents));
await dbContext.SaveChangesAsync(cancellationToken);      // the order and the event: one transaction
return Result<PlaceOrderResult>.Success(new PlaceOrderResult(order.Id));

// Fulfilment/Inbound/CreateShipment.cs (written once, then yours)
public Task ConsumeAsync(ConsumeContext<OrderPlaced> context, CancellationToken cancellationToken)
{
    context.DbContext.Shipments.Add(new Shipment { Id = Guid.NewGuid(), OrderId = context.Message.OrderId, Reference = context.Message.Reference, Status = "Pending" });
    return Task.CompletedTask;     // don't save: the inbox saves this with the message id, in one transaction
}
```

## What it generates

Paths for Clean Architecture (a vertical slice puts them in the Api project's matching folders).

| File | Owner |
|---|---|
| `Application/Common/Messaging/IIntegrationEvent.cs`, `IOutbox.cs`, `IMessageConsumer.cs` (+ `ConsumeContext<T>`) | generated |
| `Infrastructure/Messaging/OutboxMessage.cs`, `InboxMessage.cs` and their `…Configuration.cs` (tables `OutboxMessages`, `InboxMessages`; `apply` adds the migration) | generated |
| `Infrastructure/Messaging/Outbox.cs` (IOutbox on EF Core), `OutboxDispatcher.cs` (hosted service), `IMessageTransport.cs`, `HttpMessageTransport.cs`, `MessageSignature.cs` | generated |
| `Infrastructure/Messaging/InboxProcessor.cs`, `InboundRoute.cs`, `MessageRoutes.cs` (type → consumer, from the spec), `MessagingCleanup.cs` (hosted service), `MessagingOptions.cs`, `MessagingJson.cs`, `MessagingRegistration.cs` | generated |
| `Api/Messaging/InboxEndpoint.cs` (Minimal API) or `InboxController.cs` (controllers) | generated |
| `Features/<Feature>/IntegrationEvents/<Event>.cs` per declared event | generated |
| `Features/<Feature>/Inbound/<Message>.cs` per consumed message | generated |
| `Features/<Feature>/Inbound/<Consumer>.cs` per consumed message | **once**: yours |
| In each publishing command's handler: `using`s, the `IOutbox outbox` service and a reminder comment | hook fills |
| `Api/PackRegistrations.cs`: `AddLunaMessaging(services, configuration)` | hook fill |

## How it works

**Outbox.** `IOutbox.Add(dbContext, event)` serializes the event (camelCase JSON) into an
`OutboxMessage` tracked by *your* DbContext. Nothing is stored until your `SaveChangesAsync`, and then
it is stored in the same transaction as your changes. An event added after the last save is never
stored, so add it before. The message id is a version 7 GUID; the correlation id of the request is kept.

**Dispatcher.** Every `PollInterval` (1 s), in one transaction: take a non-blocking database lock
(`pg_try_advisory_xact_lock` on PostgreSQL, `sp_getapplock` owned by the transaction on SQL Server),
read up to `BatchSize` unsent messages in `Sequence` order, send each, mark it sent, commit. Only the
instance holding the lock sends, so with several instances every message goes once and in order; the
lock dies with the transaction, also when the process does. A failed send waits `RetryBaseDelay`,
doubling to `MaxRetryDelay`, and the messages after it wait too (order holds); after `MaxAttempts` the
message gets `FailedAt` and `LastError` and the rest go on. A crash between send and commit sends that
batch again: delivery is **at least once**, and the inbox makes it effectively once.

**Inbox.** `POST <inboxRoute>` with the JSON body and headers `Luna-Message-Id` (GUID),
`Luna-Message-Type`, optional `Luna-Occurred-At`, `X-Correlation-ID` and `Luna-Signature`
(`sha256=` + hex HMAC-SHA256 of `"{id}.{type}.{body}"`). The processor checks the signature, finds the
route, reads the body, then in one transaction inserts the `InboxMessages` row (keyed by message id),
runs the consumer, saves and commits. Answers: `200 {"status":"processed"}`; `200 {"status":"duplicate"}`
for an id already processed (also for a copy racing it: the claim is `INSERT ... ON CONFLICT DO
NOTHING` on PostgreSQL, `INSERT ... WHERE NOT EXISTS` under an update lock on SQL Server, so one copy
wins and the other waits, then finds the id taken); `400` bad headers or
body; `401` bad signature; `422` no consumer for the type; `500` the consumer threw (nothing saved, the
sender retries).

**Cleanup.** Every `Cleanup:Interval`, sent outbox rows and inbox rows older than `Cleanup:Retention`
are deleted. Unsent and failed outbox rows are kept. Keep the retention longer than any sender may
redeliver: a message redelivered after its inbox row is gone is processed again.

## Settings (`Messaging` section; all optional, defaults in code)

```json
"Messaging": {
  "SigningKey": "<from a secret store>",
  "Outbox": {
    "Enabled": true, "PollInterval": "00:00:01", "BatchSize": 20,
    "MaxAttempts": 10, "RetryBaseDelay": "00:00:02", "MaxRetryDelay": "00:05:00", "SendTimeout": "00:00:10",
    "DefaultDestination": "https://fulfilment.internal/api/v1/messages/inbox",
    "Destinations": { "orders.order-placed.v1": "https://fulfilment.internal/api/v1/messages/inbox" }
  },
  "Cleanup": { "Enabled": true, "Interval": "01:00:00", "Retention": "7.00:00:00" }
}
```

- `SigningKey`: set it on both sides. With it, outgoing messages are signed and the inbox refuses
  unsigned ones; without it the inbox accepts any message, so set it outside development.
- `Outbox:Enabled: false` stores messages but doesn't send them from this process (run the dispatcher in
  a worker instead, or hold messages back).
- To retry a failed message: `UPDATE "OutboxMessages" SET "FailedAt" = NULL, "Attempts" = 0 WHERE "MessageId" = '…'`.

## Plugging in a broker

Implement `IMessageTransport.SendAsync` with the broker's client (publish to a topic named after
`message.Type`, set the message id as the broker's message id, return when the broker confirms, throw
when it doesn't) and register it after the pack, for example in `InfrastructureDependencyInjection`:
`services.AddSingleton<IMessageTransport, ServiceBusTransport>();` (the last registration wins). On
the receiving side, a broker subscription calls `InboxProcessor.ReceiveAsync(new InboundEnvelope(...))`
with the broker message's id, type and body: the inbox stays the same.
A broker-only receiver can leave `SigningKey` unset (the broker authenticates), or pass the
broker message's `Luna-Signature` property along.

Authentication for the HTTP transport (a bearer token, a client certificate) goes in its handler
chain: register it yourself after the pack,
`services.AddSingleton<IMessageTransport>(sp => new HttpMessageTransport(new HttpClient(new MyTokenHandler { InnerHandler = new SocketsHttpHandler() }), sp.GetRequiredService<IOptionsMonitor<MessagingOptions>>()));`.
The transport keeps its own long-lived `HttpClient` rather than one from `IHttpClientFactory` so the
app's default resilience handler (retries, timeouts) doesn't stack on top of the dispatcher's own
retries and backoff.

## Packages

Clean Architecture's Infrastructure project gets `Microsoft.Extensions.Options.ConfigurationExtensions`
10.0.16 (binding the `Messaging` section). A vertical slice needs nothing: ASP.NET Core has it.

## Limits

- One consumer per message type per service. Two features consuming one type is an `apply` error.
- Order is per service, across all its events; a message that keeps failing holds the ones after it
  until `MaxAttempts` (about 14 minutes with the defaults).
- One dispatcher sends at a time per database. Fine for hundreds of messages a second; beyond that,
  use a broker transport.
- Exactly once covers the database. A consumer's other side effects (an e-mail, an HTTP call) are not
  rolled back; make them idempotent with `context.MessageId`.
- The inbox endpoint is anonymous except for the signature: put it behind your service-to-service
  authentication if you have one.
- Adding fields to an event is safe (receivers ignore unknown fields); renaming or removing one breaks
  receivers that read it: add a new event `type` (`...v2`) instead.

## How it was proven

[`packs/samples/luna-messaging/prove.sh`](../samples/luna-messaging/prove.sh) applies
[`shopfront.yaml`](../samples/luna-messaging/shopfront.yaml), writes the handler body and consumer,
builds with warnings as errors, runs the tests, starts PostgreSQL in Docker, runs the migrations and
the Api (two instances for the concurrency check), and checks through the API and the tables:

1. An order and its outbox row are written by one transaction (same `xmin`); placing a duplicate
   order fails and leaves neither a second order nor a second outbox row.
2. The dispatcher sends the event; the inbox records its id; the consumer ran once (one shipment);
   the correlation id flows order → outbox → inbox → shipment.
3. One message id posted twice: `processed`, then `duplicate`, one shipment. Ten copies at once: ten
   200s, one shipment. Wrong signature 401, unknown type 422, missing id or bad body 400.
4. Dispatcher off, order placed, Api killed with SIGKILL; restarted against a dead receiver: the
   message is retried with backoff and keeps its error; killed again; restarted: delivered once,
   consumed once, `Attempts` = failed tries + 1.
5. Two instances dispatching at once, 40 orders: all sent on the first try, 40 shipments, no
   duplicate deliveries, sent in sequence order.
6. Cleanup removes sent outbox rows and inbox rows past the retention and keeps unsent ones.

It then applies the sample as Wolverine (Clean Architecture, Minimal API), Mediator in a vertical slice
with controllers, Wolverine in a vertical slice, and on SQL Server (Mediator; Wolverine with
controllers), writes the same code, builds each, and checks that none has a build warning the same
spec without the pack doesn't have. Finally it runs the Wolverine one against PostgreSQL: an order's
event is delivered and consumed once, and posting it again is a duplicate. The SQL Server shapes are
built, not run.

`validate` on [`bad-key.yaml`](../samples/luna-messaging/bad-key.yaml) and
[`bad-values.yaml`](../samples/luna-messaging/bad-values.yaml) shows the messages for a misspelt key
and for bad values.
