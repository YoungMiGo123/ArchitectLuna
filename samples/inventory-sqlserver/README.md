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

Spec: [`inventory-sqlserver.yaml`](inventory-sqlserver.yaml). Generated solution: [`InventoryService/`](InventoryService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply inventory-sqlserver.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd samples/inventory-sqlserver/InventoryService
dotnet build
docker compose up --build        # SQL Server plus the API on http://localhost:8080/swagger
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
GET    /api/stock
POST   /api/stock
GET    /api/stock/find-low-stock/{warehouseId}
DELETE /api/stock/{id}
GET    /api/stock/{id}
PUT    /api/stock/{id}
PUT    /api/stock/{id}/adjust-stock
GET    /api/warehouses
POST   /api/warehouses
DELETE /api/warehouses/{id}
GET    /api/warehouses/{id}
PUT    /api/warehouses/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/inventory-sqlserver/inventory-sqlserver.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
