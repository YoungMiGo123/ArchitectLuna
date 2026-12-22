# No persistence: handlers you fill in yourself

`persistence: none`. Every handler, CRUD included, is a placeholder that throws `NotImplementedException` inside its protected region. Use this when data lives behind another API, stored procedures or a library of your own. Also vertical slice, and a `decimal` field with a rule.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `none` |
| `architecture` | `vertical-slice` |
| `apiStyle` | `minimal-api` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `manual` (default) |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`PricingGateway/`](../../generated-samples/PricingGateway/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/PricingGateway
dotnet build
dotnet test
dotnet run --project src/PricingGateway.Api    # http://localhost:23961/swagger
```

## What to look at

- `PricingGateway/src/PricingGateway.Api/Features/Quotes/CreateQuote/CreateQuoteHandler.cs`: a CRUD handler with no storage: the region is yours
- `PricingGateway/src/PricingGateway.Api/Features/Quotes/PriceProduct/`: a bespoke query

## Routes

```
GET    /api/v1/quotes
POST   /api/v1/quotes
GET    /api/v1/quotes/price-product
DELETE /api/v1/quotes/{id}
GET    /api/v1/quotes/{id}
PUT    /api/v1/quotes/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/no-persistence/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
