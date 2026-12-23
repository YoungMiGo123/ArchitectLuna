# Inventory: EF Core + SQL Server, controllers, apply on generate

EF Core with SQL Server in Clean Architecture, MVC controllers, and `database.applyMode: on-generate`: each `apply` also runs the solution's Migrations project against the database, and only warns when it can't reach one. A bespoke `update` command with its own rules (`AdjustStock`) and a query whose single `...Id` param goes in the URL (`FindLowStock`).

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
`dotnet run --project src/InventoryService.Migrations` (creates the tables), then
`dotnet run --project src/InventoryService.Api` ([workflows](../../docs/guide/workflows.md#databases-and-migrations)).

With the database running, `dotnet test` runs the generated tests.

Run against SQL Server 2022 through its AppHost (`dotnet run --project src/InventoryService.AppHost`) on
2026-12-23 (Story 10.1): the Migrations project created the tables, then create, read, list, update and
delete answered as expected, a negative quantity got 400, and the warehouse was still there after a
restart. `AdjustStock` answers 500 until its handler body is written. The AutoWorkshop sample was run the
same way on SQL Server, in both layouts and through all five rounds (links, unique fields, enums,
hand-written handlers, a field rename and an entity rename that kept their data, and a removal).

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
