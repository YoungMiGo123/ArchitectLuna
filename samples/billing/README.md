# Billing: two entities in one feature, bespoke operations, rules

The sample from the main README. The `Invoices` feature holds two entities, so `LineItem` nests under `/api/invoices/line-items`. `VoidInvoice` and `SearchInvoices` are bespoke operations next to the CRUD. Rules on `AmountCents` and `Currency`, and the automatic `EmailAddress()` on `Customer.Email`.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `in-memory` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `minimal-api` |
| `framework` | `net10.0` |
| `solutionFormat` | `slnx` |
| `database.applyMode` | `manual` (default) |

Spec: [`billing.yaml`](billing.yaml). Generated solution: [`BillingService/`](BillingService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply billing.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd samples/billing/BillingService
dotnet build
dotnet test
dotnet run --project src/BillingService.Api    # http://localhost:5080/swagger
```

## What to look at

- `BillingService/src/BillingService.Application/Features/Invoices/VoidInvoice/VoidInvoiceHandler.cs`: a bespoke handler: a placeholder inside a protected region
- `BillingService/src/BillingService.Application/Features/Invoices/CreateInvoice/CreateInvoiceHandler.cs`: a CRUD handler with real storage code
- `BillingService/src/BillingService.Application/Features/Invoices/CreateInvoice/CreateInvoiceValidator.cs`: rules from the spec plus the automatic ones
- `BillingService/src/BillingService.Application/Common/Behaviors/ValidationBehavior.cs`: validation runs in the Mediator pipeline before every handler; endpoints never call validators
- `BillingService/src/BillingService.Api/Common/ProblemDetailsExceptionHandler.cs`: every error becomes an RFC 7807 Problem Details response
- `BillingService/src/BillingService.Infrastructure/InMemoryStore.cs`: the in-memory storage, behind `IInMemoryStore` in Application

## Routes

```
GET    /api/customers
POST   /api/customers
DELETE /api/customers/{id}
GET    /api/customers/{id}
PUT    /api/customers/{id}
GET    /api/invoices
POST   /api/invoices
GET    /api/invoices/line-items
POST   /api/invoices/line-items
DELETE /api/invoices/line-items/{id}
GET    /api/invoices/line-items/{id}
PUT    /api/invoices/line-items/{id}
GET    /api/invoices/search-invoices/{customerId}
DELETE /api/invoices/{id}
GET    /api/invoices/{id}
PUT    /api/invoices/{id}
PUT    /api/invoices/{id}/void-invoice
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/billing/billing.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
