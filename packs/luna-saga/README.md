# luna-saga: orchestrated sagas

A saga (or process manager) is a piece of work that spans several steps that can't share one
database transaction: reserve stock, charge a card, book a courier. luna-saga runs the steps in
order and **saves the saga after every step**, so a crash or a deploy half way through carries on
from the last saved step. When a step fails for good, or the saga runs past its timeout, it
**undoes the steps already done, last first** (compensation). A background service resumes
interrupted sagas after a restart, runs sagas handed to it, and times out overdue ones.

Use it when one request (or event) starts work that touches several systems or aggregates and must
either finish or be put back. For a single aggregate, a plain handler and a transaction are simpler.

It works with both adapters (`mediator`, `wolverine`), both architectures (`clean-architecture`,
`vertical-slice`), both API styles, and keeps saga state in the solution's own database through EF
Core: `persistence: efcore-postgres` or `efcore-sqlserver` (anything else stops `apply` with a
message saying so).

## Switch it on

```yaml
packs:
  - source: ../packs/luna-saga          # a folder; or a zip/git/NuGet/S3/Azure source (docs/packs.md)
    options:
      endpoint: true                    # GET /api/v1/sagas/{id} (default true)
```

## Spec keys

| Key | On | Value |
|---|---|---|
| `luna-saga/sagas` | a feature | the feature's sagas (a list) |
| `luna-saga/starts` | a command | the name of the saga the command's handler starts |

```yaml
features:
  - name: Orders
    commands:
      - name: PlaceOrder
        kind: action
        luna-saga/starts: OrderFulfilment         # the handler gets OrderFulfilmentSaga
        fields: [CustomerId: Guid, Sku: string, Quantity: int, AmountCents: long, ShipTo: string, Carrier: string]
        returns: [OrderId: Guid, SagaId: Guid, SagaStatus: string]
    luna-saga/sagas:
      - name: OrderFulfilment                     # unique in the solution; stored with each saga
        description: Fulfils a placed order.      # optional, for the generated comments
        data:                                     # the saga's data: Name: Type, like entity fields
          - OrderId: Guid
          - Sku: string
          - Quantity: int
          - AmountCents: long
          - PaymentId: Guid?                      # ? = may be empty; [] = a list (string[])
          - Notes: string[]
        steps:                                    # in the order they run (1 to 12)
          - { name: ReserveStock, compensate: ReleaseStock }
          - { name: ChargePayment, compensate: RefundPayment, retries: 2x }
          - { name: BookShipment, compensate: CancelShipment, timeout: 20s }
          - MarkOrderFulfilled                    # just a name: a step that can't be undone
        timeout: 2m                               # the whole saga; leave out for no limit
```

- **Step**: a class name, or `{ name, compensate, timeout, retries }`. `compensate` names the action
  that undoes the step; the step class then gets `CompensateAsync`. `timeout` is per attempt
  (default `Sagas:DefaultStepTimeout`, 1 minute). `retries` is how many more tries after an error,
  written `0x` to `10x` (default `0x`); the same count applies to the step's compensation.
- **Durations**: a whole number and a unit, `ms`, `s`, `m`, `h` or `d`: `500ms`, `30s`, `5m`, `2h`.
- **Data types**: `string`, `bool`, `int`, `long`, `decimal`, `double`, `Guid`, `DateTime`,
  `DateTimeOffset`, `DateOnly`, `TimeOnly`, `TimeSpan`, each with `?` and/or `[]`.

`validate` checks all of it, with the spec line and a "did you mean":

```text
bad-key.yaml:17:9: features[0].commands[0].luna-saga/start: pack luna-saga 1.0.0 has no key 'luna-saga/start'. Its keys: luna-saga/sagas (on a feature), luna-saga/starts (on a command). Did you mean 'luna-saga/starts'?
bad-value.yaml:23:18: features[0].luna-saga/sagas[0].timeout: luna-saga/sagas: '0.timeout' is '2 minutes', which should be a whole number and a unit: ms, s, m, h or d, such as 30s, 5m or 2h.
```

## What it generates

Paths for clean architecture (`<App>.Application`, `<App>.Infrastructure`, `<App>.Api`); in a
vertical slice they land in the Api project (`Common/Sagas`, `Persistence/Sagas`, `Sagas`).

| File | Ownership | What |
|---|---|---|
| `Application/Common/Sagas/SagaStatus.cs` | generated | `SagaStatus` (Running, Completed, Compensating, Compensated, Failed, TimedOut), `SagaHistoryAction` |
| `Application/Common/Sagas/SagaStep.cs` | generated | `ISagaStep<TData>`, `ICompensatingSagaStep<TData>`, `SagaStepContext<TData>`, `SagaStepFailedException` |
| `Application/Common/Sagas/SagaDefinition.cs` | generated | `SagaDefinition<TData>`, `ISagaDefinition`, `SagaStepDefinition` |
| `Application/Common/Sagas/ISagaRunner.cs` | generated | `ISagaRunner` (RunAsync, StartAsync, FindAsync), `SagaStartOptions`, `SagaSnapshot`, `SagaHistoryEntry` |
| `Infrastructure/Sagas/SagaState.cs` | generated | the `Sagas` table's entity |
| `Infrastructure/Sagas/SagaStateConfiguration.cs` | generated | its EF Core configuration (picked up by the DbContext, so `apply` adds the migration) |
| `Infrastructure/Sagas/SagaRunner.cs` | generated | runs steps, saves after each, retries, timeouts, compensation, leases; logs and traces |
| `Infrastructure/Sagas/SagaWorker.cs` | generated | the background service (`SagaWorker`) and its wake-up signal |
| `Infrastructure/Sagas/SagaOptions.cs` | generated | settings, bound from the `Sagas` section |
| `Api/Sagas/GetSagaEndpoint.cs` or `Api/Sagas/SagasController.cs` | generated | `GET /api/v<n>/sagas/{id}` (option `endpoint`) |
| `<feature>/Sagas/<Saga>/<Saga>Data.cs` | generated | the saga's data record |
| `<feature>/Sagas/<Saga>/<Saga>SagaDefinition.cs` | generated | the steps in spec order, with compensations, timeouts, retries |
| `<feature>/Sagas/<Saga>/<Saga>Saga.cs` | generated | the starter: `RunAsync`, `StartAsync`, `FindAsync` |
| `<feature>/Sagas/<Saga>/Steps/<Step>.cs` | **once** | your step: `ExecuteAsync` and, with `compensate`, `CompensateAsync` |

It also fills three hooks: `handler.services` (a command with `luna-saga/starts` gets
`<Saga>Saga` as a constructor parameter, or a `Handle` parameter with Wolverine),
`handler.before-body` (a comment showing how to start the saga) and `registrations.services`
(`PackRegistrations.cs`: options, runner, background service, tracing source, and per saga its
definition, starter and steps).

## Using it

```csharp
// In the PlaceOrder handler body (Mediator: _orderFulfilmentSaga; Wolverine: orderFulfilmentSaga):
var options = new SagaStartOptions { SagaId = order.Id };           // same id twice = the same saga
var saga = await _orderFulfilmentSaga.RunAsync(data, options, cancellationToken);   // runs now, returns the final state
var saga = await _orderFulfilmentSaga.StartAsync(data, options, cancellationToken); // returns at once; the background service runs it
```

A step (written once, then yours):

```csharp
public sealed class ChargePayment : ICompensatingSagaStep<OrderFulfilmentData>
{
    public async Task ExecuteAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken)
    {
        if (declined) throw new SagaStepFailedException("The card was declined.");   // for good: no retries
        // any other exception is retried (retries: 2x)
        context.Data.PaymentId = payment.Id;                                         // saved when this returns
    }

    public Task CompensateAsync(SagaStepContext<OrderFulfilmentData> context, CancellationToken cancellationToken) { /* refund */ }
}
```

`GET /api/v1/sagas/{id}` answers `{ success, payload: { id, sagaType, status, currentStep,
currentStepName, data, history: [{ at, action, step, attempt, detail, durationMs }], lastError,
createdAt, updatedAt, completedAt, timeoutAt } }`, or 404.

## How it behaves

- **Saved after every step.** Before a step the saga is saved with its lease; after it, with the step's
  changes to the data and the next step. A crash between the two runs the step again: write steps so
  a second run does no harm (key what they create on `context.SagaId`, check before creating).
- **Failure.** After its retries (waiting `RetryDelay`, doubling, up to `MaxRetryDelay`) a failing step
  starts compensation: every *finished* step with a compensation is undone, last first; the failed
  step itself isn't (it should leave nothing behind). Status `Compensated`, `LastError` says why.
- **Timeout.** The saga's own timeout (or `SagaStartOptions.Timeout`) cancels the running step and
  undoes the finished ones: status `TimedOut`. A saga found overdue by the background service is
  undone the same way. Compensations have no saga deadline, only their per-attempt timeout.
- **A compensation that keeps failing** ends the saga as `Failed`, with `LastError` naming the steps
  not undone: that one needs a person.
- **Leases and versions.** A runner owns a saga for the running step's timeout plus `LeaseDuration`.
  When it dies, the lease runs out and any instance's background service takes the saga over
  ("Resumed" in the history). Every save checks a version column, so two instances never both move a
  saga on. On a graceful stop a running saga gives its lease up at once ("Interrupted").
- **Tracing and logs.** Every step and compensation runs in a span of the `Luna.Sagas` ActivitySource
  (registered with OpenTelemetry), tagged `saga.id`, `saga.type`, `saga.step`, `saga.action`,
  `saga.attempt`; the runner logs each step, failure, compensation and end with the saga's id.

## Settings (`Sagas` section, or `Sagas__<Name>` environment variables)

| Setting | Default | What |
|---|---|---|
| `WorkerEnabled` | `true` | run the background service on this instance |
| `PollInterval` | `00:00:05` | how often it looks for sagas to resume, start or time out |
| `LeaseDuration` | `00:00:30` | how long past a step's timeout a dead runner's saga waits before it is taken over |
| `DefaultStepTimeout` | `00:01:00` | per attempt, for steps without `timeout` |
| `RetryDelay` / `MaxRetryDelay` | `00:00:01` / `00:00:30` | the wait before the first retry, doubling up to the maximum |
| `MaxConcurrency` | `4` | sagas the background service runs at once per instance |
| `BatchSize` | `20` | sagas it picks up per look |

## Packages

None: the pack uses what the generated projects already reference (EF Core, hosting, logging,
OpenTelemetry in the Api).

## Limits

- At most **12 steps** per saga (the engine runs a template per saga, not per step within one, so the
  pack has a step template per position).
- `retries` is written `2x`, not `2`: the engine's spec validation stops on a number inside a pack key
  (see the gaps in the pack's report); switch to plain numbers once that is fixed.
- Data field names are checked by `apply` (a template error), not by `validate`: the engine's schema
  subset can't check a mapping's key names.
- Renaming a saga or a step, or retyping a data field, affects sagas still running: finish or drain them
  first. Removing a step leaves its class file (yours) until you delete it.
- The `GET /sagas/{id}` endpoint shows saga data as saved; secure it (or set `endpoint: false`).
- The background service polls; with the default EF Core logging, each poll writes one SQL log line at
  Information. Set `Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore.Database.Command` to
  `Warning` to keep the logs quiet.

## How it was proven

`packs/samples/luna-saga/prove.sh` applies [`shop.yaml`](../samples/luna-saga/shop.yaml) (an order
service: ReserveStock -> ChargePayment -> BookShipment -> MarkOrderFulfilled), writes the step logic
from `packs/samples/luna-saga/code/`, applies again (steps and handler body kept), builds with no
warnings, runs `dotnet test`, starts Postgres 17 in Docker, runs the migrations and the Api, and checks
through the API and the database rows:

1. happy path run in the request (ChargePayment fails once and is retried): `Completed`, payment and
   shipment rows, stock taken once;
2. a step that fails for good: `Compensated`, RefundPayment then ReleaseStock, stock given back;
3. a 4-second saga handed to the background service whose carrier never confirms: cut off,
   compensated, `TimedOut`;
4. `kill -9` while BookShipment runs, then a restart: the background service resumes at BookShipment
   and completes; ReserveStock and ChargePayment ran once (one reservation, one payment);
5. a graceful stop mid-step: "Interrupted", lease given up, resumed at once after the restart.

It then applies and builds the Wolverine, vertical-slice, vertical-slice + Wolverine + controllers
and SQL Server shapes (no warnings beyond those of the same shape without the pack), runs the
Wolverine shape (happy path, failing step, timeout), checks that `persistence: none` is refused, and
that `validate` explains `bad-key.yaml` and `bad-value.yaml`.
