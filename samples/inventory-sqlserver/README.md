# Inventory: EF Core + SQL Server, controllers, apply on generate

EF Core with SQL Server in Clean Architecture, MVC controllers, and `database.applyMode: on-generate`: each `apply` tries `dotnet ef database update` and only warns when it can't (no `dotnet-ef`, no migrations yet, or no database). A bespoke `update` command with its own rules (`AdjustStock`) and a query whose single `...Id` param goes in the URL (`FindLowStock`).

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `efcore-sqlserver` |
| `architecture` | `clean-architecture` |
| `apiStyle` | `controllers` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `slnx` (default) |
| `database.applyMode` | `on-generate` |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`InventoryService/`](../../generated-samples/InventoryService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/InventoryService
dotnet build
docker compose up --build        # SQL Server plus the API on http://localhost:26867/swagger
```

Without Docker, start SQL Server yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/InventoryService.Api`. With this sample's apply mode nothing creates the tables for you: add an EF Core
migration first ([workflows](../../docs/guide/workflows.md#databases-and-migrations)).

With the database running, `dotnet test` runs the generated tests.

Not run against SQL Server here (no SQL Server was available). Being Clean Architecture with EF Core, it likely needs the same one-line package pin as [clinic-booking](../clinic-booking/) to start.

## What to look at

- `InventoryService/src/InventoryService.Api/Features/Stock/StockController.cs`: one controller for the whole feature, CRUD plus `AdjustStock` and `FindLowStock`
- `InventoryService/src/InventoryService.Infrastructure/InventoryServiceDbContext.cs`: the DbContext, implementing an interface Application owns
- `InventoryService/src/InventoryService.Infrastructure/PersistenceRegistration.cs`: SQL Server registration with retry on failure

## Routes

```
GET    /api/v1/stock
POST   /api/v1/stock
GET    /api/v1/stock/find-low-stock/{warehouseId}
DELETE /api/v1/stock/{id}
GET    /api/v1/stock/{id}
PUT    /api/v1/stock/{id}
PUT    /api/v1/stock/{id}/adjust-stock
GET    /api/v1/warehouses
POST   /api/v1/warehouses
DELETE /api/v1/warehouses/{id}
GET    /api/v1/warehouses/{id}
PUT    /api/v1/warehouses/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/inventory-sqlserver/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
