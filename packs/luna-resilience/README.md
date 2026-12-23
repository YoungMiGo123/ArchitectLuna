# luna-resilience

Typed HTTP clients for the services your service calls, declared in the spec. Each client gets its
own resilience pipeline (Microsoft.Extensions.Http.Resilience on Polly): a total timeout, retries
with backoff, a circuit breaker and a per-attempt timeout. Its settings start from the spec and can
be changed per environment in configuration. When a call fails for good, the client throws one
exception type, `DownstreamException`, and one that no handler catches answers 502, 503 (with
`Retry-After`) or 504 as Problem Details instead of 500.

Use it when a handler calls another HTTP service (payments, shipping, a partner API) and you want
each dependency to fail fast and predictably instead of hanging requests or retrying blindly.

## Switch it on

```yaml
packs:
  - source: ./packs/luna-resilience        # or a git/NuGet/zip source, see docs/packs.md
```

## Spec keys

| Key | Where | Value |
|---|---|---|
| `luna-resilience/clients` | the solution (top level) | the services this one calls |
| `luna-resilience/uses` | a command or query | client names: the handler gets each one injected |

```yaml
luna-resilience/clients:
  - name: Payments                          # IPaymentsClient; configuration Resilience:Clients:Payments
    description: The payments service.      # optional: the client's XML doc
    baseAddress: https://payments.internal  # a default: Resilience:Clients:Payments:BaseAddress overrides it
    retry:                                  # all optional; defaults shown
      count: 3                              # retries after the first attempt, 0 to 10 (0: none)
      backoff: exponential                  # constant | linear | exponential
      delay: 2s                             # the first wait (a Retry-After header wins)
      jitter: true
      unsafeMethods: false                  # true: also retry POST/PUT/PATCH/DELETE (only if the service is idempotent)
    timeout:
      attempt: 10s                          # one attempt
      total: 30s                            # every attempt and the waits between them
    circuitBreaker:
      failureRatio: 10%                     # opens when this share of attempts fails...
      minimumThroughput: 100                # ...out of at least this many...
      samplingDuration: 30s                 # ...in this window,
      breakDuration: 5s                     # and stays open this long before one trial call
    operations:                             # optional: calls generated for you
      - name: CreateCharge                  # CreateChargeAsync(CreateChargeRequest request, ...)
        description: Charges the customer.
        method: POST                        # GET | POST | PUT | PATCH | DELETE
        path: /charges
        request: { OrderId: Guid, AmountCents: long, Currency: string }   # sent as camelCase JSON
        response: { ChargeId: string, Status: string }                   # read as camelCase JSON
      - name: GetCharge                     # GetChargeAsync(string chargeId, ...)
        method: GET
        path: /charges/{chargeId}           # {name} parts become string parameters, URL-escaped
        response: { ChargeId: string, Status: string, AmountCents: long }

features:
  - name: Orders
    commands:
      - name: PayOrder
        kind: update
        luna-resilience/uses: [Payments]    # PayOrderHandler gets IPaymentsClient paymentsClient
```

Durations are `200ms`, `2s` or `1m`. Field types are C# types (`string`, `long`, `Guid`, `decimal`,
`DateTimeOffset`, ...), `?` for optional, `[]` for a list. Without `operations` the client is empty
and you write every call in its Methods files.

## What it generates

Clean architecture paths (vertical slice: everything in the Api project, the client next to its
interface under `Common/Clients/`).

| File | Ownership |
|---|---|
| `Application/Common/Clients/DownstreamException.cs`: the exception and `DownstreamFailure` (Unreachable, TimedOut, CircuitOpen, BadResponse) | generated |
| `Application/Common/Clients/<Name>/I<Name>Client.cs`: the declared calls | generated |
| `Application/Common/Clients/<Name>/<Name>Contracts.cs`: request and response records | generated |
| `Application/Common/Clients/<Name>/I<Name>Client.Methods.cs`: your own calls (partial interface) | **once**, yours |
| `Infrastructure/Clients/<Name>/<Name>Client.cs`: the typed client | generated |
| `Infrastructure/Clients/<Name>/<Name>Client.Methods.cs`: your calls' code (partial class, use `_http` and `DownstreamResponse`) | **once**, yours |
| `Infrastructure/Clients/DownstreamResponse.cs`: status check and JSON read | generated |
| `Api/Common/Resilience/ResilientClientRegistration.cs`: `AddResilientClient<T, TImpl>` and the pipeline | generated |
| `Api/Common/Resilience/Clients/<Name>ClientSetup.cs`: the client's spec settings | generated |
| `Api/Common/Resilience/ResilientClientOptions.cs`: the settings, checked at startup | generated |
| `Api/Common/Resilience/DownstreamFailureHandler.cs`: Polly's exceptions to `DownstreamException` | generated |
| `Api/Common/Resilience/DownstreamExceptionHandler.cs`: 502/503/504 Problem Details | generated |

Fills: `registrations.services` (one call in `PackRegistrations.cs`) and `handler.services` (the
clients of `luna-resilience/uses`).

## How it works

- `AddHttpClient<IPaymentsClient, PaymentsClient>("Payments")` with the base address from the named
  options, then `DownstreamFailureHandler` (outermost), then the client's own
  `AddResilienceHandler("Payments", ...)`: total timeout → retry → circuit breaker → attempt timeout.
- **It replaces the Api's default, it doesn't stack on it.** The Api project calls
  `ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler())`, and defaults run before
  a client's own configuration whatever the order. Each pack client calls
  `RemoveAllResilienceHandlers()` before adding its own pipeline, so it has exactly one. (That API is
  marked for evaluation in Microsoft.Extensions.Http.Resilience 10.x, EXTEXP0001; the call is
  wrapped in a `#pragma` with a comment.) The proof shows it: a failed POST reaches the stub once,
  where the standard handler would have retried it.
- **Configuration**: `Resilience:Clients:<Name>` has the spec's shape: `BaseAddress`, `Retry:Count`,
  `Retry:Backoff`, `Retry:Delay` (`00:00:02`), `Retry:Jitter`, `Retry:UnsafeMethods`,
  `Timeout:Attempt`, `Timeout:Total`, `CircuitBreaker:FailureRatio` (`0.5`),
  `CircuitBreaker:MinimumThroughput`, `CircuitBreaker:SamplingDuration`,
  `CircuitBreaker:BreakDuration`. Environment variables: `Resilience__Clients__Payments__BaseAddress`.
  Bad values stop the app at startup with a message per problem; changes reload the pipeline.
- Retries cover network errors, attempt timeouts and 408, 429 and 5xx answers.
- A non-success answer after the retries, an empty or unreadable body: `BadResponse` (502). An open
  circuit: `CircuitOpen` (503, `Retry-After` = the break). A timeout: `TimedOut` (504). No
  connection: `Unreachable` (502). The problem has `code` (`downstream_circuitopen`, ...) and
  `client`, never the downstream's own body. A handler can catch `DownstreamException` to fall back.

## Packages

None added: Microsoft.Extensions.Http.Resilience (and Polly) are already in the Api project, and every
file that uses them is there. `pack.yaml` lists it for the Api project as a safety net (left out
when the project already has it).

## Limits

- Calls take path parameters (strings) and a JSON body. Query strings, headers (an API key, an
  idempotency key), other content types: write those calls in the Methods files.
- A client's constructor is generated (`HttpClient` only); to authenticate, add a
  `DelegatingHandler` in your own code (`services.AddHttpClient<...>().AddHttpMessageHandler`).
- `retry.count` and `circuitBreaker.minimumThroughput` are checked by `plan`/`apply`, not by
  `validate`: the engine's schema check fails on a number in a pack key today, so their schema
  accepts any value and the templates check them. Every other value is checked by `validate`.
- `luna-resilience/uses` naming a client that isn't declared shows up as a compile error (the type
  isn't there): a hook can't read a solution-level key yet.

## How it was proven

`packs/samples/luna-resilience/prove.sh` applies `storefront.yaml` (an order service with a Payments
and a Shipping client), writes the three handlers, builds, runs the tests, starts PostgreSQL and a
stub of both services (`stub.py`), and checks with curl: a working call; the circuit opening (503,
`Retry-After`, no calls reach the stub) and closing after the break; two 503s retried into a 200
(three calls at the stub); a failed POST not retried (502, one call); a hung service cut to 504
after two 1s attempts in about 2.2s. It then applies and builds the spec with Wolverine, vertical
slice and controllers, and checks `validate` on `bad-misspelt-key.yaml` and `bad-value.yaml`.
