# Catalog: Wolverine, EF Core + PostgreSQL, vertical slice, controllers, .sln

Almost every option set away from its default: Wolverine handlers, EF Core with PostgreSQL, one project (vertical slice), MVC controllers, a classic `.sln` file, and tables created at startup.

| Option | Value |
|---|---|
| `adapter` | `wolverine` |
| `persistence` | `efcore-postgres` |
| `architecture` | `vertical-slice` |
| `apiStyle` | `controllers` |
| `framework` | `net10.0` |
| `solutionFormat` | `sln` |
| `database.applyMode` | `on-startup` |

Spec: [`catalog.yaml`](catalog.yaml). Generated solution: [`CatalogService/`](CatalogService/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply catalog.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd samples/catalog/CatalogService
dotnet build
docker compose up --build        # PostgreSQL plus the API on http://localhost:8080/swagger
```

Without Docker, start PostgreSQL yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/CatalogService.Api`. The API creates its tables when it starts.

With the database running, `dotnet test` runs the generated tests.

Run against PostgreSQL 16: tables created at startup, create and paged list work.

## What to look at

- `CatalogService/src/CatalogService.Api/Features/Products/ProductsController.cs`: one `[ApiController]` per feature at `/api/products`, one action per operation
- `CatalogService/src/CatalogService.Api/Features/Products/CreateProduct/CreateProductHandler.cs`: a Wolverine handler: a static method that receives the `DbContext` as a parameter
- `CatalogService/src/CatalogService.Api/Persistence/`: entities, the `DbContext`, `PersistenceRegistration` and the startup database initializer
- `CatalogService/docker-compose.yml`: PostgreSQL plus the API

## Routes

```
GET    /api/categories
POST   /api/categories
DELETE /api/categories/{id}
GET    /api/categories/{id}
PUT    /api/categories/{id}
GET    /api/products
POST   /api/products
GET    /api/products/find-by-sku
DELETE /api/products/{id}
GET    /api/products/{id}
PUT    /api/products/{id}
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/catalog/catalog.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
