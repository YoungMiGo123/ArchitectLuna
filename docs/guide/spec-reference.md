# Spec file reference

A spec file is one YAML file that describes a whole solution. `architect-luna apply <spec>`
turns it into a .NET solution, and running the same command after editing the file brings the
solution up to date. This page lists every key the file accepts.

- [The whole file at a glance](#the-whole-file-at-a-glance)
- [Solution options](#solution-options) (top-level keys)
- [features](#features), [entities](#entities), [fields](#fields), [rules](#rules),
  [commands](#commands), [queries](#queries)
- [Routes](#routes): which URL each operation gets
- [Names](#names), [types](#field-types) and [what the loader checks](#what-the-loader-checks)

## The whole file at a glance

```yaml
solution: BillingService            # required
adapter: mediator                   # mediator | wolverine
persistence: in-memory              # none | in-memory | efcore-postgres | efcore-sqlserver | marten
architecture: clean-architecture    # clean-architecture | vertical-slice
apiStyle: minimal-api               # minimal-api | controllers
apiVersion: 1                       # in every route: /api/v1/... (or none)
framework: net10.0                  # net10.0 | net11.0
solutionFormat: slnx                # slnx | sln
database:
  applyMode: manual                 # manual | on-generate | on-startup

features:                           # list of features
  - name: Invoices                  # required
    entities:                       # optional: each entity gets full CRUD
      - name: Invoice               # required
        fields:
          - CustomerId: Guid        # shorthand: Name: Type
          - name: AmountCents       # long form: needed for rules
            type: long
            rules: [GreaterThan(0)]
          - { name: VoidedAt, type: "DateTime?", readOnly: true }   # only your own command sets it
    commands:                       # optional: operations beyond CRUD
      - name: VoidInvoice           # required
        kind: update                # create | update | delete | action
        fields: [Reason: string]
        returns: Invoice            # optional: an entity or a list of fields; the Id when left out
        route: /api/invoices/{id}/void   # optional
    queries:                        # optional
      - name: SearchInvoices        # required
        params: [CustomerId: Guid]
        returns: Invoice            # an entity, or a list of fields
        paged: true                 # or collection: true
        route: /api/invoices/search      # optional
```

Only `solution` is required. `architect-luna spec init` writes a commented starter spec, and
`architect-luna schema` prints a JSON Schema for spec files: with the schema next to a spec (`spec
init` and `spec export` put it there, with a `# yaml-language-server: $schema=...` line at the
top), editors such as VS Code with the YAML extension autocomplete keys and values and underline
mistakes as you type. In this repository the sample specs are already mapped to the schema (`.vscode/settings.json`).

 A spec with no `features` is valid and gives an empty solution that
builds and runs (health checks, Swagger, logging, and so on), which you can grow later.

Keys are case-sensitive and written in camelCase (`apiStyle`, not `ApiStyle` or `api-style`).
Values are written in lower kebab-case (`efcore-postgres`), as on the command line.

## Solution options

These are fixed when the solution is first created. Changing one of them in the spec of an
existing solution stops `apply` with an error, because converting a solution in place isn't
supported; `apiVersion` and `database.applyMode` are the exceptions and can change at any time.

### `solution` (required)

The solution's name. It becomes the solution file name, the folder name, the project name
prefix (`BillingService.Api`, `BillingService.Application`, …) and the root C# namespace, so it
must be a valid C# name: letters, digits and `_`, not starting with a digit. `my-shop` and
`My.Shop` are refused; use `MyShop`.

### `adapter`

How a request reaches its handler. Default: `mediator`.

| Value | What you get |
|---|---|
| `mediator` | The MIT-licensed [Mediator](https://github.com/martinothamar/Mediator) library (source-generated). Handlers are classes implementing `IRequestHandler<TRequest, TResult>` with constructor injection. |
| `wolverine` | [Wolverine](https://wolverinefx.net). Handlers are static `Handle` methods that receive their dependencies as parameters. |

Both produce the same routes, status codes and JSON. `mediatr` was the old default and is refused
with a message explaining how to move an existing project to `mediator`.

### `persistence`

Where handlers keep data. Default: `in-memory`.

| Value | Storage | Needs a database? | Entity classes | Shared storage file |
|---|---|---|---|---|
| `in-memory` | a dictionary per entity, lost when the process stops | no | `Entities/<Name>.cs` | `InMemoryStore.cs` |
| `none` | nothing: CRUD handlers throw `NotImplementedException` inside a region, for you to fill in | no | none | none |
| `efcore-postgres` | EF Core with PostgreSQL (Npgsql) | yes, `docker compose up` starts one | `Entities/<Name>.cs` | `<Solution>DbContext.cs` |
| `efcore-sqlserver` | EF Core with SQL Server | yes, `docker compose up` starts one | `Entities/<Name>.cs` | `<Solution>DbContext.cs` |
| `marten` | Marten: PostgreSQL as a document store | yes, `docker compose up` starts one | `Documents/<Name>.cs` | none (Marten's session covers every document) |

For the database providers the generated `docker-compose.yml` includes the database, and
`src/<Solution>.Api/appsettings.Development.json` has a `Default` connection string for a database
on `localhost`.

### `architecture`

Which projects the code lands in. Default: `clean-architecture`. Either way the solution also gets
a .NET Aspire `AppHost` project (runs the API, and its database if any, with a dashboard).

| Value | Projects |
|---|---|
| `clean-architecture` | `Api` (endpoints, startup), `Application` (commands, queries, handlers, validators, request/response contracts), `Domain` (entities), `Infrastructure` (storage). Application never references Infrastructure; storage is reached through an interface Application owns. Three test projects. |
| `vertical-slice` | One `Api` project; each operation's files sit together under `Features/<Feature>/<Operation>/`. One test project. |

### `apiStyle`

How endpoints are hosted. Default: `minimal-api`.

| Value | What you get |
|---|---|
| `minimal-api` | One endpoint class per operation, each implementing `IEndpointDefinition`, found and mapped at startup. |
| `controllers` | One `[ApiController]` per route group (`InvoicesController`, and `LineItemsController` for a second entity, both in `Features/Invoices/`) with one action per operation, routed at `/api/v1/<feature>[/<entity>]` (`[Route("api/v1/[controller]")]`, with the controller name turned into kebab-case: `PurchaseOrdersController` → `/api/v1/purchase-orders`). |

Same routes and responses either way.

### `apiVersion`

The version in every route. Default for a new solution: `1`, which gives `/api/v1/invoices`. Allowed: a
whole number from 1, or `none` for `/api/invoices`.

- A `route:` under `/api` gets the version too: `/api/invoices/{id}/void` becomes
  `/api/v1/invoices/{id}/void`. One that names a version (`/api/v2/...`) or isn't under `/api` stays as written.
- An existing solution created without a version keeps its routes until its spec sets `apiVersion`.
- It can change at any time, but every route moves and clients have to follow. `plan` shows it.
- Only one version of an operation is generated. To serve the old and new side by side, add a command or
  query with a `route:` under the other version.

### `framework`

Target framework. Default: `net10.0`. Allowed: `net10.0`, `net11.0`. `net11.0` needs the .NET 11
SDK installed; without it `apply` stops before writing anything and says so. Every NuGet package
the tool adds is pinned to a version known to work with the chosen framework.

### `solutionFormat`

Default: `slnx` (the XML solution format .NET 10 creates). Use `sln` for the classic format if a
tool you use can't open `.slnx` yet. Note that a classic `.sln` gets new random project ids each
time a solution is created, so two fresh solutions from the same spec differ in those lines.

### `database.applyMode`

When database changes (tables, EF Core migrations, Marten schema) are applied. Default: `manual`.
Only matters for `efcore-postgres`, `efcore-sqlserver` and `marten`.

| Value | Behaviour |
|---|---|
| `manual` | The tool never touches a database. The AppHost and `docker compose` run the solution's Migrations project before the API; anywhere else you run it ([workflows](workflows.md#databases-and-migrations)). |
| `on-generate` | Each `apply`/`generate` also runs the Migrations project. Best effort: if the database isn't reachable, it prints a warning and carries on. |
| `on-startup` | The same as `manual` for a solution with a Migrations project, because its API never changes the schema. In a solution made before that project existed, the API applies changes when it starts. |

`database` must be a mapping with only `applyMode` in it.

## include

Keeps one file per feature, the recommended layout for any real spec. Each entry is a file or a folder (every `*.yaml` and `*.yml` under it) next
to or below the spec, and each included file is one feature, with the same keys as an entry under
`features:`. Sample: [commerce](../../samples/commerce/).

```yaml
include:
  - features
```

## features

A list. Each feature is a group of related operations that share a URL prefix and a folder.

| Key | Type | Required | Meaning |
|---|---|---|---|
| `name` | C# name | yes | Folder name and URL segment (`OrderLines` → `/api/v1/order-lines`). The URL segment is the name in kebab-case, not pluralized, so name features the way you want the URL to read (`Orders`, not `Order`). |
| `module` | C# name | no | Groups features into a bounded context: code under `Features/<Module>/<Feature>/` and routes under `/api/v1/<module>/`. Tables stay in the default schema. |
| `entities` | list | no | Data the feature owns. Each entity gets Create, Update, Delete, GetById and GetAll. |
| `commands` | list | no | Operations that change data beyond CRUD. |
| `queries` | list | no | Reads beyond GetById/GetAll. |

A feature may have no entities at all: then it holds only bespoke commands and queries, all of
them placeholders for you to fill in (see the [custom-operations sample](../../samples/custom-operations/)).

## entities

| Key | Type | Required | Meaning |
|---|---|---|---|
| `name` | C# name | yes | Class name, singular (`Invoice`). Used in operation names: `CreateInvoice`, `GetAllInvoices`. |
| `fields` | list of [fields](#fields) | no | The entity's properties. `Id` (a `Guid`) is added for you, and so are the fields of its behaviours; don't list them. |
| `behaviours` | list | no | Common behaviour, each an interface the entity implements. Default `[audit, correlation]`; `[]` for none. See below. |
| `renamedFrom` | C# name | no | The entity's previous name, to rename it and keep its rows. See [renaming an entity](#renaming-an-entity). |
| `noOverlap` | mapping | no | Two rows' periods may not overlap, such as two bookings of one machine. See [no overlapping periods](#no-overlapping-periods). |

| Behaviour | Interface | What it does |
|---|---|---|
| `audit` | `IAudit` | `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, filled in on every save |
| `correlation` | `ICorrelation` | `CorrelationId`: the `X-Correlation-ID` of the request that last wrote the row |
| `softDelete` | `ISoftDelete` | `IsDeleted`: `DELETE` marks the row instead of removing it, and reads leave marked rows out |

Changing an entity's behaviours changes its table, so add a migration (or recreate a development database).

For each entity you get:

| Operation | HTTP | Success |
|---|---|---|
| `Create<Entity>` | `POST /api/v1/<feature>` | 201 Created, `Location` header, body has the new id |
| `Update<Entity>` | `PUT /api/v1/<feature>/{id}` | 200 OK |
| `Delete<Entity>` | `DELETE /api/v1/<feature>/{id}` | 204 No Content |
| `Get<Entity>ById` | `GET /api/v1/<feature>/{id}` | 200 OK |
| `GetAll<Entities>` | `GET /api/v1/<feature>?page=1&pageSize=20` | 200 OK, paged; each [link](#links-between-entities) is also a filter (`&customerId=...`) |

Those URLs are for the feature's first entity. Later entities in the same feature nest under it:
see [Routes](#routes).

### Renaming an entity

```yaml
# features/customers.yaml: Customer becomes Client, in the same feature
name: Customers
entities:
  - name: Client
    renamedFrom: Customer
    fields: [...]
# features/vehicles.yaml: links follow the new name in the same edit
      - { name: CustomerId, type: Guid, references: Client }
```

`apply` needs no `--allow-removals` and reports `renamed: entity Customers.Customer -> Client`. Its classes and
operations get the new name (`CreateClient`, `ClientResult`); the routes stay, because they come from the feature.
The EF Core migration, `RenameCustomerToClient`, renames the table, its primary key and indexes, and the foreign keys
that point at it, so its rows stay. Hand-written code in the old files' regions moves to the new files with the
entity's name changed in it, `apply` lists each moved file (`files.moved`) and each region to review, and keeps a copy
of every old file in `.architect/removed/`. Code of yours outside those files that names the old classes needs the new
names. A `references:` or `returns:` that still names the old entity is an error that says what to write.
With Marten the documents stay in the old entity's table, `mt_doc_customer`, and the renamed one starts empty.
Leaving `renamedFrom` in the spec afterwards is harmless; take it out before you give another entity the old name.

### No overlapping periods

```yaml
- name: Booking
  behaviours: [audit, softDelete]
  noOverlap: { from: StartsAt, to: EndsAt, per: MachineId }
  fields:
    - { name: MachineId, type: Guid, references: Machine }
    - StartsAt: DateTimeOffset
    - EndsAt: DateTimeOffset?
```

| Key | Required | Meaning |
|---|---|---|
| `from` | yes | The field the period starts at: a required `DateOnly`, `DateTime` or `DateTimeOffset`. |
| `to` | yes | The field it ends at, of the same type. Optional (`DateTimeOffset?`) means an empty end is no end. |
| `per` | no | The field that groups rows, such as `MachineId`: only rows with the same value can clash. Left out, every row is compared. A required single value. |
| `endTaken` | no | `true` when the end itself is taken: a booking until the 5th and one from the 5th clash. Default `false`, so back-to-back periods are fine. Use `true` for whole days (`DateOnly`). |

- Create and Update answer **409** when another row's period overlaps, and say which row and its period.
  A `to` before `from` (or equal to it, unless `endTaken`) answers 400.
- Soft-deleted rows don't count; neither does the row being updated.
- Under load it still holds: of many requests for the same period, exactly one succeeds, with every provider.
  EF Core on PostgreSQL gets an **exclusion constraint** in the migration (`EX_<Table>_NoOverlap`, with the
  `btree_gist` extension); a migration that adds it to a table whose rows already overlap stops with a
  message and changes nothing. SQL Server and Marten take a lock on the group (`sp_getapplock`, a
  PostgreSQL advisory lock) for the check and the save; in-memory takes a lock in the process.
- Changing the rule (another `per`, `endTaken`) adds a migration that replaces the constraint; removing it
  drops the constraint.

## fields

Fields appear under entities (`fields`), commands (`fields`) and queries (`params`). Each item can
be written three ways:

```yaml
fields:
  - CustomerId: Guid            # 1. shorthand mapping: Name: Type
  - "Reference:string"          # 2. the command line's Name:Type string
  - name: AmountCents           # 3. long form
    type: long
    rules: [GreaterThan(0)]
```

| Key (long form) | Type | Required | Meaning |
|---|---|---|---|
| `name` | C# name | yes | Property name, PascalCase by convention (`DueDate`). JSON uses camelCase (`dueDate`). |
| `type` | C# type | yes | See [field types](#field-types). |
| `rules` | list of strings | no | Validation [rules](#rules). Also on query `params`, but not on `returns`. |
| `readOnly` | `true` \| `false` | no | Entity fields only. The field is stored and returned, but Create and Update don't accept it: only a handler you write sets it. Use it for state such as `CancelledAt`, so that an ordinary PUT can't undo a cancel. Takes no `rules`. |
| `references` | entity name | no | Entity fields only, type `Guid` or `Guid?`. See [links between entities](#links-between-entities). |
| `values` | list of names | with `type: enum` | See [enums](#enums). |
| `default` | a value of the field's type | no | See [default values](#default-values). |
| `unique` | `true` \| `false` | no | Entity fields only. See [unique fields](#unique-fields). |
| `renamedFrom` | field name | no | Entity fields only. The field's previous name, to rename it and keep its column and data; keep its type and default for the rename. |

### Links between entities

```yaml
- name: CustomerId
  type: Guid
  references: Customer
```

- Create and Update answer 400 (`Customer '...' was not found.`) when the customer doesn't exist or is
  soft-deleted. An empty optional link (`Guid?`) isn't checked.
- Deleting a row another entity still points to answers 409. A soft-deleted entity's row stays, so it
  can always be deleted.
- EF Core also gets a foreign key. On an existing database that is a new migration, which fails while
  rows with an unknown id are there. Marten gets the checks but no foreign key.
- `Customer` can be in any feature. Without `references` nothing is checked.
- The entity's list takes the link as an optional filter: `GET /api/v1/vehicles?customerId=<id>` lists
  one customer's vehicles (paged, with the count of what matches), and filters combine
  (`?customerId=...&mechanicId=...`). A link can't be named `Page` or `PageSize`, which the list uses for
  paging.

### Unique fields

```yaml
- name: SerialNumber
  type: string
  unique: true
```

- Create and Update answer 409 (`Another Machine already has this SerialNumber.`) when another row has the value.
- EF Core and Marten also get a unique index, so two requests at the same moment can't both succeed. The
  `in-memory` store only has the check.
- Empty optional values don't count, and neither do soft-deleted rows: their value can be used again.
- Text is compared the way the database does it: PostgreSQL sees `A-1` and `a-1` as different, SQL Server
  normally doesn't.
- On an existing EF Core database the index is a new migration, which fails while there are duplicates.
- With `readOnly`, make the field optional unless your own code fills it in on Create: two rows that both
  have the empty text `""` are duplicates.

### Enums

```yaml
- name: Status
  type: enum                                  # or enum? when it may be empty
  values: [Available, Rented, Retired]
```

- On an entity called Machine this generates the C# enum `MachineStatus` (owner, then field). Commands declare
  one the same way. Any other field, `params` or `returns` can use it by that name: `params: [Status: MachineStatus?]`.
- Stored, sent and accepted as text, also in Swagger. Upper and lower case don't matter in a request; an
  unknown or missing value answers 400.
- A `readOnly` enum starts as its [default](#default-values), or else as the first value. A required enum added
  to an entity gives its existing rows that value too.
- Values are C# names. Renaming or removing one doesn't change stored rows; update those first, or reading
  them fails.

### Default values

```yaml
- { name: Currency, type: string, default: USD }
- { name: IsActive, type: bool, default: true }
- { name: RentalCount, type: int, default: 0, readOnly: true }
```

- For `string`, `bool`, `int`, `long`, `decimal`, `double` and enums, optional or not.
- **Create and bespoke commands:** a request that leaves the field out gets the default. An explicit `null` is
  not the same as leaving it out.
- **Update (PUT):** the field has to be sent, or the answer is 400. PUT replaces the whole row, so filling in the
  default would silently undo a stored value.
- **`readOnly`:** a new row starts with it.
- **Existing rows:** adding a field with a default to an EF Core entity gives existing rows the value in the
  migration. Older Marten documents read as the default, but a query for that value doesn't find them until
  they are saved again.
- Not together with `unique`. Rules still run, so a default has to pass them.

A short list can also be written inline: `fields: [Reason: string, Notes: string?]`.

### Field types

The type is written into the generated C# as you write it, so any C# type the chosen persistence
can store works. A type or rule the tool doesn't know gives a warning, with a suggestion when it looks like
a typo; it never stops `apply`, because it may be your own. These are used in the samples and build with every persistence option:

| Type | Notes |
|---|---|
| `string` | Required by default (`NotEmpty()` is added). |
| `string?` | Optional text. |
| `Guid`, `Guid?` | Ids of other entities (`CustomerId: Guid`). `NotEmpty()` is added to non-nullable Guids. |
| `int`, `long`, `decimal` (and their `?` forms) | For money, the samples use whole cents in a `long` (`AmountCents`). |
| `bool` | |
| `enum`, `enum?` | A fixed set of `values`, see [enums](#enums). |
| `DateOnly`, `TimeOnly`, `DateTime`, `DateTimeOffset` (and `?` forms) | Use `DateTimeOffset` for a moment in time: any offset is accepted. EF Core + PostgreSQL stores and returns it in UTC (the same moment); SQL Server and Marten keep the offset. A `DateTime` must be UTC (`2027-01-05T07:00:00Z`) with EF Core + PostgreSQL. |

A `?` at the end makes a field optional: no `NotEmpty()` is added and the JSON value may be
`null`. There are no collections yet; see [known limits](known-limits.md) for the workaround.

## rules

Each rule is a [FluentValidation](https://docs.fluentvalidation.net) call written exactly as it
would follow `RuleFor(x => x.Field).` in C#, including the brackets:

```yaml
rules:
  - GreaterThan(0)
  - MaximumLength(200)
  - "InclusiveBetween(1, 10)"                    # has a comma: quote it inside [ ]
  - 'Matches("^[A-Z]{3}$")'                      # has double quotes: wrap in single quotes
  - 'Matches(@"^\+?[0-9 ]{7,15}$")'              # backslash: make it a C# verbatim string with @
  - 'NotEmpty().WithMessage("Say why.")'          # rules can be chained
  - Must(code => code == code.ToUpperInvariant()) # any expression FluentValidation accepts
  - GreaterThan(x => x.StartDate)                 # compares with another field or query parameter
```

A rule that takes nothing may leave off its brackets (`NotEmpty`, `NotNull`, `Empty`, `Null`,
`EmailAddress`, `CreditCard`, `IsInEnum`): they are added for you. Any other rule without its
closing bracket (`GreaterThan`, `NotEmpty().WithMessage`) is an `invalid-value` error from
`validate`. Beyond that, rules are not checked by the tool; a mistake shows up as a compile error in the generated
`<Operation>Validator.cs` when you build. Some rules are added for you, before yours:

| Field | Rule added automatically |
|---|---|
| non-nullable `string` | `NotEmpty()` |
| non-nullable `Guid`, `DateTime`, `DateTimeOffset` or `DateOnly` | `NotEmpty()` |
| an enum | `IsInEnum()` |
| a `string` whose name contains `Email` | `EmailAddress()` |
| a `string` whose name contains `Currency` | `MaximumLength(3)` |
| an `int`/`long`/`decimal` named `PageSize` or `PageNumber` | `GreaterThan(0)` |

An automatic rule you also write yourself appears once. On an entity's string field, a `MaximumLength(n)` (written or
automatic) or `Length(min, n)` also sizes the EF Core column: `varchar(n)` on PostgreSQL, `nvarchar(n)` on SQL Server,
so the database refuses what the validator refuses. Making the limit smaller on an existing field gives the warning
`column-shortened`: the migration fails if a stored value is longer. Validators run in the
request pipeline before the handler, in both adapters and both API styles. A failed rule gives a
400 Problem Details response listing every problem per field:

```json
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"One or more validation errors occurred.","status":400,
 "instance":"POST /api/v1/todos","errors":{"Title":["'Title' must not be empty."]},
 "traceId":"00-9ceb...-00","correlationId":"feb2a501-..."}
```

YAML tip: in a `[ ]` list a comma separates items, so `[InclusiveBetween(1, 10)]` is read as two
rules and the build fails. Quote it, or use a block list with one rule per line.

## commands

Bespoke commands: operations that change data and aren't plain CRUD (approve, cancel, transfer).
Their handlers are generated as placeholders that throw `NotImplementedException` inside a
protected region, where you write the logic. Your code there is kept on every later `apply`. The
database is ready to use in it; see [the cookbook](cookbook.md#write-the-logic-of-a-bespoke-operation).

| Key | Type | Required | Default | Meaning |
|---|---|---|---|---|
| `name` | C# name | yes | | Operation name, verb first (`CancelOrder`). |
| `kind` | `create` \| `update` \| `delete` \| `action` | no | `create` | `create` → POST, 201 with a `Location`; `update` → PUT with `{id}` in the URL; `delete` → DELETE with `{id}`; `action` → POST, 200 without a `Location`, for something that stores nothing (a price quote). |
| `fields` | list of [fields](#fields) | no | | The request body. Rules allowed. For `update` and `delete`, the `{id}` from the URL is added for you; don't list `Id`. Without fields the endpoint takes no body. |
| `returns` | entity name, or list of [fields](#fields) without rules | no | the `Id` | What comes back, as for a [query](#queries): an entity (its `Id` and fields) or fields of its own. A `create`'s result needs an `Id`, because its `Location` header is made from it. An `action` must have one. A `delete` answers 204 without a body, so it takes no `returns`. |
| `collection` | `true` \| `false` | no | `false` | Returns a list of `returns`. Not for a `create`. |
| `route` | string | no | inferred | Explicit URL, e.g. `/api/requests/{id}/reject`. Under `/api` it gets the [version](#apiversion) too. |

```yaml
commands:
  - name: ExtendBooking
    kind: update
    fields: [Days: int]
    returns: [EndsOn: DateOnly, TotalCents: long]
  - name: QuoteBooking              # POST, answers 200 with the price
    kind: action
    fields: [Days: int]
    returns: [TotalCents: long]
```

## queries

Bespoke reads beyond GetById and GetAll. Handlers are placeholders, like bespoke commands.

| Key | Type | Required | Meaning |
|---|---|---|---|
| `name` | C# name | yes | Operation name (`SearchInvoices`). |
| `params` | list of [fields](#fields) | no | Bound from the query string, or from the URL when the route has a matching `{param}`. Once one of them has `rules`, the query gets a validator, which also adds the automatic rules to the others. Removing the last rule deletes that validator, so it needs `--allow-removals`; without it the old rules stay in force. |
| `returns` | entity name, or list of [fields](#fields) without rules | no | What comes back: an entity (its `Id` and fields) or fields of its own. Without it, the result repeats the parameters. |
| `collection` | `true` \| `false` | no | Returns a list of `returns`. |
| `paged` | `true` \| `false` | no | Returns one page of a list, with `page` and `pageSize` in the query string, like GetAll. |
| `route` | string | no | Explicit URL. |

```yaml
queries:
  - name: ListCustomerInvoices
    params: [CustomerId: Guid]
    returns: Invoice
    paged: true
  - name: GetMonthlyTotals
    params: [Year: int]
    returns: [Month: int, TotalCents: long]
    collection: true
  - name: SearchAvailableEquipment
    params:
      - StartDate: DateOnly
      - { name: EndDate, type: DateOnly, rules: [GreaterThan(x => x.StartDate)] }
    returns: Equipment
    collection: true
```

The result, response, mapping, endpoint and OpenAPI types follow from this; only the handler body is
left to write. A result that names an entity follows it when its fields change.

## Routes

All routes start with `/api/v1/` followed by the feature name in kebab-case. An explicit `route`
always wins, apart from the version ([`apiVersion`](#apiversion)); otherwise:

| What | Route |
|---|---|
| CRUD of a feature's first entity | `/api/v1/invoices`, `/api/v1/invoices/{id}` |
| CRUD of a later entity in the same feature | `/api/v1/invoices/line-items`, `/api/v1/invoices/line-items/{id}` (entity name, plural, kebab-case) |
| bespoke command in a feature with entities | `POST /api/v1/invoices/issue-invoice`; `update`/`delete`: `PUT /api/v1/invoices/{id}/void-invoice` |
| bespoke query in a feature with entities | `GET /api/v1/invoices/search-invoices?customerId=…`; with exactly one param ending in `Id`: `GET /api/v1/invoices/list-for-customer/{customerId}` |
| bespoke command in a feature without entities | the plain feature route: `POST /api/v1/reports`; `update`/`delete`: `PUT /api/v1/reports/{id}` |
| bespoke query in a feature without entities | no params: `GET /api/v1/reports`; one param ending in `Id`: `GET /api/v1/reports/{reportId}`; otherwise `GET /api/v1/reports/get-statistics?from=…` |

Adding a second entity never changes the first entity's routes. If two operations would end up
with the same method and route (for example two explicit routes, or two `create` commands in a
feature without entities), `apply` stops with a `route clash` error naming both, before writing anything.
The routes each sample got are listed in its README.

## Names

Every `name` (solution, feature, entity, command, query, field) must be a valid C# name: letters,
digits and `_`, not starting with a digit. Use PascalCase. Names must be unique where they meet:
two features can't share a name, two entities in one feature can't, two fields on one entity
can't, and a bespoke command can't reuse a CRUD name such as `CreateInvoice`.

Renaming is a removal plus an addition: the old files go (with `--allow-removals`, backed up if
you edited them) and new ones are generated. Move any code you wrote by hand across yourself.

## What the loader checks

`architect-luna validate <spec>` (and `apply`, which runs the same checks first) reads the whole
spec before touching anything and reports every problem at once, each as `file:line:column`, its
path in the file, and what's wrong, with a suggestion for a misspelt key:

```
typo.yaml is not valid (4 problem(s)):
  - typo.yaml:2:1: spec: unknown key 'adaptor'. Allowed keys: solution, adapter, persistence, architecture, apiStyle,
framework, solutionFormat, database, features. Did you mean 'adapter'?
  - typo.yaml:3:14: spec.persistence: unknown value 'postgres'. Valid values: none, in-memory, efcore-postgres,
efcore-sqlserver, marten.
  - typo.yaml:9:13: features[0].entities[0].fields[0]: expected 'Name: Type' or 'Name:Type', got 'Total decimal'.
  - typo.yaml:10:13: features[0].entities[0].fields[1]: 'type' is required.
```

Unknown keys are errors, so a typo never passes silently. `validate --endpoints` also lists the
routes the spec produces. After the file itself, the model it describes is checked (duplicate names, route clashes), and on an existing solution the fixed
settings are compared. Nothing is written until all of that passes. More messages and their
fixes: [troubleshooting](troubleshooting.md).
