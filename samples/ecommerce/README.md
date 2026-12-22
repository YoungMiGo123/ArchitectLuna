# E-commerce (domain sample): Mediator, EF Core + PostgreSQL, vertical slice, .sln

An online shop: catalog (products and categories), customers, and orders with order lines. Mediator, PostgreSQL, vertical slice, controllers, classic `.sln`. `Product` keeps `/api/v1/catalog` (the feature name) and `Category` nests under it, which is why feature names should read the way you want the URL to read.

| Option | Value |
|---|---|
| `adapter` | `mediator` |
| `persistence` | `efcore-postgres` |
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
docker compose up --build        # PostgreSQL plus the API on http://localhost:26238/swagger
```

Without Docker, start PostgreSQL yourself, set `ConnectionStrings__Default` to point at it, and run
`dotnet run --project src/ShopApi.Migrations` (creates the tables), then `dotnet run --project src/ShopApi.Api`.

With the database running, `dotnet test` runs the generated tests.

## What to look at

- `ShopApi/src/ShopApi.Api/Features/Orders/`: CRUD for two entities plus place, cancel and ship operations
- `ShopApi/src/ShopApi.Api/Features/Orders/OrdersController.cs`: one controller for orders and order lines; `[controller]` becomes `orders`
- `ShopApi/ShopApi.sln`: the classic solution format

## Routes

```
GET    /api/v1/catalog
POST   /api/v1/catalog
GET    /api/v1/catalog/categories
POST   /api/v1/catalog/categories
DELETE /api/v1/catalog/categories/{id}
GET    /api/v1/catalog/categories/{id}
PUT    /api/v1/catalog/categories/{id}
GET    /api/v1/catalog/search-products
DELETE /api/v1/catalog/{id}
GET    /api/v1/catalog/{id}
PUT    /api/v1/catalog/{id}
GET    /api/v1/customers
POST   /api/v1/customers
DELETE /api/v1/customers/{id}
GET    /api/v1/customers/{id}
PUT    /api/v1/customers/{id}
GET    /api/v1/orders
POST   /api/v1/orders
GET    /api/v1/orders/list-customer-orders/{customerId}
GET    /api/v1/orders/order-lines
POST   /api/v1/orders/order-lines
DELETE /api/v1/orders/order-lines/{id}
GET    /api/v1/orders/order-lines/{id}
PUT    /api/v1/orders/order-lines/{id}
POST   /api/v1/orders/place-order
DELETE /api/v1/orders/{id}
GET    /api/v1/orders/{id}
PUT    /api/v1/orders/{id}
PUT    /api/v1/orders/{id}/cancel-order
PUT    /api/v1/orders/{id}/mark-order-shipped
```

## Make it yours

Copy the spec, change `solution:` and the features, and apply it wherever you keep code:

```bash
cp samples/ecommerce/solution.yaml ~/src/my-api.yaml
architect-luna apply ~/src/my-api.yaml
```

Every key is explained in the [spec reference](../../docs/guide/spec-reference.md).
