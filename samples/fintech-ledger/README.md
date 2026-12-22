# Fintech ledger (domain sample): Wolverine, Marten, controllers

A small double-entry ledger: accounts, journal entries and postings. Wolverine handlers, Marten (PostgreSQL as a document store), Clean Architecture, controllers. Money is whole cents in `long` fields; the account type is a `string` limited to five values by a `Must(...)` rule, the workaround for enums.

| Option | Value |
|---|---|
| `adapter` | `wolverine` |
| `persistence` | `marten` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `controllers` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `on-startup` |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`LedgerService/`](../../generated-samples/LedgerService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/LedgerService
dotnet build
docker compose up --build        # PostgreSQL plus the API on http://localhost:26835/swagger
```

Without Docker, start PostgreSQL yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/LedgerService.Api`. The API creates its tables when it starts. Marten doesn't create the database itself, so create it first (`createdb ledgerservice`); Docker does that for you.

With the database running, `dotnet test` runs the generated tests.

Run against PostgreSQL 16: create, paged list and the `Type` rule work; `post-transfer` answers 500 until its handler is written, as expected.

## What to look at

- `LedgerService/src/LedgerService.Domain/Documents/`: Marten documents instead of EF entities
- `LedgerService/src/LedgerService.Infrastructure/PersistenceRegistration.cs`: Marten registration and schema creation at startup
- `LedgerService/src/LedgerService.Application/Features/Journal/PostTransfer/PostTransferHandler.cs`: where transfer logic would go; bespoke handlers get no dependencies yet (see [known limits](../../docs/guide/known-limits.md))

## Routes

```
GET    /api/v1/accounts
POST   /api/v1/accounts
GET    /api/v1/accounts/get-account-balance
DELETE /api/v1/accounts/{id}
GET    /api/v1/accounts/{id}
PUT    /api/v1/accounts/{id}
PUT    /api/v1/accounts/{id}/close-account
GET    /api/v1/journal
POST   /api/v1/journal
GET    /api/v1/journal/get-trial-balance
POST   /api/v1/journal/post-transfer
GET    /api/v1/journal/postings
POST   /api/v1/journal/postings
DELETE /api/v1/journal/postings/{id}
GET    /api/v1/journal/postings/{id}
PUT    /api/v1/journal/postings/{id}
DELETE /api/v1/journal/{id}
GET    /api/v1/journal/{id}
PUT    /api/v1/journal/{id}
PUT    /api/v1/journal/{id}/reverse-entry
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/fintech-ledger/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
