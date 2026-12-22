# E-commerce (domain sample): Mediator, EF Core + SQL Server, vertical slice, .sln

An online shop: catalog (products and categories), customers, and orders with order lines. Mediator, SQL Server, vertical slice, controllers, classic `.sln`. `Product` keeps `/api/catalog` (the feature name) and `Category` nests under it, which is why feature names should read the way you want the URL to read.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `efcore-sqlserver` |
| `architecture` | `vertical-slice` |
| `apiStyle` | `controllers` |
| `framework` | `net10.0` (default) |
| `solutionFormat` | `sln` |
| `database.applyMode` | `on-startup` |

Spec: [`solution.yaml`](solution.yaml). Generated solution: [`ShopApi/`](../../generated-samples/ShopApi/), produced by
[`samples/regenerate.sh`](../regenerate.sh) running `architect-luna apply solution.yaml`. Nothing in it
was written by hand.

## Run it

```bash
cd generated-samples/ShopApi
dotnet build
docker compose up --build        # SQL Server plus the API on http://localhost:8080/swagger
```

Without Docker, start SQL Server yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/ShopApi.Api`. The API creates its tables when it starts.

With the database running, `dotnet test` runs the generated tests.

Not run against SQL Server here (no SQL Server was available); it builds and its spec is covered by the sample check.

## What to look at

- `ShopApi/src/ShopApi.Api/Features/Orders/`: CRUD for two entities plus place, cancel and ship operations
- `ShopApi/src/ShopApi.Api/Features/Orders/OrdersController.cs`: one controller for orders and order lines; `[controller]` becomes `orders`
- `ShopApi/ShopApi.sln`: the classic solution format

## Routes

```
GET    /api/catalog
POST   /api/catalog
GET    /api/catalog/categories
POST   /api/catalog/categories
DELETE /api/catalog/categories/{id}
GET    /api/catalog/categories/{id}
PUT    /api/catalog/categories/{id}
GET    /api/catalog/search-products
DELETE /api/catalog/{id}
GET    /api/catalog/{id}
PUT    /api/catalog/{id}
GET    /api/customers
POST   /api/customers
DELETE /api/customers/{id}
GET    /api/customers/{id}
PUT    /api/customers/{id}
GET    /api/orders
POST   /api/orders
GET    /api/orders/list-customer-orders/{customerId}
GET    /api/orders/order-lines
POST   /api/orders/order-lines
DELETE /api/orders/order-lines/{id}
GET    /api/orders/order-lines/{id}
PUT    /api/orders/order-lines/{id}
POST   /api/orders/place-order
DELETE /api/orders/{id}
GET    /api/orders/{id}
PUT    /api/orders/{id}
PUT    /api/orders/{id}/cancel-order
PUT    /api/orders/{id}/mark-order-shipped
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/ecommerce/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
