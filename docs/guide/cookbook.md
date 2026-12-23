# Cookbook

Short answers to "how do I…". Each one is a spec change unless it says otherwise; apply the spec
again afterwards (`architect-luna apply <spec>`). The sample named after each answer shows it in
a full solution.

**Spec basics**

- [Start from the smallest possible spec](#start-from-the-smallest-possible-spec)
- [Add a field](#add-a-field)
- [Make a field optional](#make-a-field-optional)
- [Validate a field](#validate-a-field)
- [Give a rule its own error message](#give-a-rule-its-own-error-message)
- [Allow only a few values](#allow-only-a-few-values)
- [Give a field a default value](#give-a-field-a-default-value)
- [Allow a value only once](#allow-a-value-only-once)
- [Store money](#store-money)

**Shape of the API**

- [Put two entities in one feature](#put-two-entities-in-one-feature)
- [Add an operation that isn't CRUD](#add-an-operation-that-isnt-crud)
- [Choose the URL yourself](#choose-the-url-yourself)
- [Have a feature with no entity](#have-a-feature-with-no-entity)
- [Use controllers instead of minimal APIs](#use-controllers-instead-of-minimal-apis)

**Storage and hosting**

- [Pick a database](#pick-a-database)
- [Run with a database on my machine](#run-with-a-database-on-my-machine)
- [Get a solution with no storage code at all](#get-a-solution-with-no-storage-code-at-all)
- [Open the solution in an older tool](#open-the-solution-in-an-older-tool-that-cant-read-slnx)

**Your own code**

- [Write the logic of a bespoke operation](#write-the-logic-of-a-bespoke-operation)
- [Add a service a handler needs](#add-a-service-a-handler-needs)
- [Add a database constraint of your own](#add-a-database-constraint-of-your-own)
- [Recover code from a removed feature](#recover-code-from-a-removed-feature)
- [Try a change without touching my solution](#try-a-change-without-touching-my-solution)
- [Bring an older solution under a spec](#bring-an-older-solution-under-a-spec)

---

## Start from the smallest possible spec

```yaml
solution: TodoApi
features:
  - name: Todos
    entities:
      - name: Todo
        fields: [Title: string, Done: bool]
```

Sample: [minimal](../../samples/minimal/).

## Add a field

Add it to the entity's `fields` and apply. Create and Update requests, responses, the entity
class, the storage mapping and the CRUD handlers all pick it up.

```yaml
        fields:
          - Title: string
          - DueOn: DateOnly?        # new
```

If you edited a CRUD handler's region for that entity, `apply` keeps your code and warns that the
region is stale: add the new field to your code by hand. Sample:
[flow-evolve-spec](../../samples/flow-evolve-spec/) step 2.

From the command line instead: `architect-luna add field Todos Todo DueOn:DateOnly?`.

## Make a field optional

End the type with `?`: `Nickname: string?`, `ReferredBy: Guid?`, `LoyaltyPoints: int?`. Optional
fields get no automatic `NotEmpty()` and may be `null` in JSON. Sample:
[fields-and-rules](../../samples/fields-and-rules/).

## Validate a field

Use the long form and list FluentValidation calls under `rules`:

```yaml
- name: Age
  type: int
  rules: ["InclusiveBetween(18, 120)"]      # quote rules that contain a comma
- name: MembershipNumber
  type: string
  rules: ['Matches("^MBR-[0-9]{6}$")']      # single quotes around rules with double quotes
- name: PhoneNumber
  type: string
  rules: ['Matches(@"^\+?[0-9 ]{7,15}$")'] # a regex with a backslash needs C#'s @"..." 
- name: CountryCode
  type: string
  rules:
    - Length(2)
    - Must(code => code == code.ToUpperInvariant())
```

A rule can compare two fields. The same works on a query's `params`, where a broken rule answers 400 too:

```yaml
params:
  - StartDate: DateOnly
  - name: EndDate
    type: DateOnly
    rules: [GreaterThan(x => x.StartDate)]
```

The [spec reference](spec-reference.md#rules) lists the rules added for you. Sample:
[fields-and-rules](../../samples/fields-and-rules/).

## Give a rule its own error message

Chain `WithMessage`; the text appears under the field in the 400 response's `errors`:

```yaml
rules:
  - 'Matches("^MBR-[0-9]{6}$").WithMessage("Use the format MBR-123456.")'
```

## Allow only a few values

```yaml
- { name: Status, type: enum, values: [Available, Rented, Retired] }
```

This generates a C# enum, `MachineStatus` for the entity Machine, stored and sent as text. Use that name as the
type elsewhere: `params: [Status: MachineStatus?]`. See [enums](spec-reference.md#enums). Sample:
[fields-and-rules](../../samples/fields-and-rules/).

## Give a field a default value

```yaml
- { name: Currency, type: string, default: USD }
```

Create may then leave it out; Update may not. With `readOnly: true` the API sets it on Create. See
[default values](spec-reference.md#default-values). Sample: [fields-and-rules](../../samples/fields-and-rules/).

## Allow a value only once

```yaml
- { name: SerialNumber, type: string, unique: true }
```

A duplicate gets 409 Conflict on Create and Update, and the database has a unique index. For a combination
of fields, [write the index yourself](#add-a-database-constraint-of-your-own). Sample:
[fields-and-rules](../../samples/fields-and-rules/).

## Store money

Whole cents in a `long`, with the currency beside it, avoids rounding problems in every database:

```yaml
- name: AmountCents
  type: long
  rules: [GreaterThan(0)]
- Currency: string           # gets MaximumLength(3) automatically
```

`decimal` works too (`MonthlyFee: decimal` in [fields-and-rules](../../samples/fields-and-rules/)).

## Put two entities in one feature

List both under `entities`. The first keeps the feature's URL; the second nests under it with
its plural name:

```yaml
- name: Orders
  entities:
    - name: Order          # /api/v1/orders, /api/v1/orders/{id}
      fields: [CustomerId: Guid]
    - name: OrderLine      # /api/v1/orders/order-lines, /api/v1/orders/order-lines/{id}
      fields: [OrderId: Guid, Quantity: int]
```

Link them by id fields (`OrderId: Guid`). Sample: [ecommerce](../../samples/ecommerce/).

## Add an operation that isn't CRUD

Add a command (changes data) or a query (reads):

```yaml
- name: Orders
  entities: [...]
  commands:
    - name: CancelOrder
      kind: update                 # PUT /api/v1/orders/{id}/cancel-order
      fields: [Reason: string?]
  queries:
    - name: ListCustomerOrders     # GET /api/v1/orders/list-customer-orders/{customerId}
      params: [CustomerId: Guid]
```

Then write what it does inside its handler's region: see
[write the logic of a bespoke operation](#write-the-logic-of-a-bespoke-operation). Sample:
[custom-operations](../../samples/custom-operations/).

## Calculate something without storing it

A price quote, a check, a preview: a command with `kind: action`. It is a POST that answers 200 with
what it `returns`, and no `Location` header, because there is nothing new to look up:

```yaml
commands:
  - name: QuoteBooking
    kind: action
    fields: [EquipmentId: Guid, Days: int]
    returns: [TotalCents: long, Currency: string]
```

Sample: [custom-operations](../../samples/custom-operations/).

## Choose the URL yourself

```yaml
commands:
  - name: RejectRequest
    kind: update
    route: /api/requests/{id}/reject
```

Use `{id}` for the id of an `update` or `delete` command. `apply` stops with a `route clash`
error if two operations end up with the same method and URL. Sample:
[custom-operations](../../samples/custom-operations/).

## Have a feature with no entity

Give it only `commands` and/or `queries`. Useful for reports, imports and integrations:

```yaml
- name: Reports
  commands:
    - name: ScheduleMonthlyReport     # POST /api/v1/reports
      fields: [Month: int, Year: int]
  queries:
    - name: GetApprovalStatistics     # GET /api/v1/reports/get-approval-statistics?from=...&to=...
      params: [From: DateOnly, To: DateOnly]
```

Sample: [custom-operations](../../samples/custom-operations/).

## Use controllers instead of minimal APIs

`apiStyle: controllers` when you create the solution. Same routes and responses; one
`[ApiController]` per route group (`/api/v1/<feature>`, `/api/v1/<feature>/<entity>`) with an action per operation. Samples: [catalog](../../samples/catalog/), [ecommerce](../../samples/ecommerce/),
[inventory-sqlserver](../../samples/inventory-sqlserver/), [fintech-ledger](../../samples/fintech-ledger/).

## Pick a database

`persistence:` when you create the solution:

| You want | Use | Sample |
|---|---|---|
| no database, data lost on restart (prototypes, demos, tests) | `in-memory` | [minimal](../../samples/minimal/) |
| PostgreSQL with EF Core | `efcore-postgres` | [clinic-booking](../../samples/clinic-booking/) |
| SQL Server with EF Core | `efcore-sqlserver` | [inventory-sqlserver](../../samples/inventory-sqlserver/) |
| PostgreSQL as a document store | `marten` | [support-desk](../../samples/support-desk/) |

## Run with a database on my machine

From the solution folder (this starts the database, creates its tables, then starts the API):

```bash
docker compose up --build
```

Without Docker, start your own PostgreSQL or SQL Server and point the API at it:

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=clinic;Username=postgres;Password=postgres"
dotnet run --project src/ClinicBooking.Api
```

See [workflows: databases and migrations](workflows.md#databases-and-migrations) for migrations.

## Get a solution with no storage code at all

`persistence: none`: every handler, CRUD included, is a placeholder that throws
`NotImplementedException` inside its region, so you can call your own services, another API, or
stored procedures. Sample: [no-persistence](../../samples/no-persistence/).

## Open the solution in an older tool that can't read `.slnx`

`solutionFormat: sln` when you create the solution. Sample:
[ecommerce](../../samples/ecommerce/).

## Write the logic of a bespoke operation

Open the handler (`Features/<Feature>/<Operation>/<Operation>Handler.cs`; in Clean Architecture
it's in the Application project) and replace the `throw` between the region markers. The database is
already open: `dbContext` with EF Core, `session` with Marten, `store` in memory. Keep that first line.

```csharp
// <architect:region name="handler-body">
await using var session = sessionFactory.CreateSession();

var appointment = await session.LoadAsync<Appointment>(message.Id, cancellationToken);
if (appointment is null)
{
    return Result<CancelAppointmentResult>.Failure(Error.NotFound($"Appointment '{message.Id}' was not found."));
}

appointment.CancelledAt = DateTimeOffset.UtcNow;
session.Store(appointment);
await session.SaveChangesAsync(cancellationToken);
return Result<CancelAppointmentResult>.Success(new CancelAppointmentResult(appointment.Id));
// </architect:region>
```

Everything between the markers is kept on every `apply`. `plan` lists the handlers that are still
placeholders. Mark a field like `CancelledAt` `readOnly: true` in the spec, so that Create and Update
can't change it, and say what a query or command returns with [`returns`](spec-reference.md#queries).

## Add a service a handler needs

Put the service in your own file (e.g. `src/<Solution>.Application/Services/ApprovalPolicy.cs`)
and register it in the scaffolded `ApplicationDependencyInjection.cs`, which the tool writes only
once: `services.AddScoped<ApprovalPolicy>();`. Then take it in the handler's `services` region,
which is kept on every `apply` too.

Wolverine, a method parameter that ends with a comma:

```csharp
// <architect:region name="services">
ApprovalPolicy policy,
// </architect:region>
```

Mediator, a field and a constructor parameter: edit the constructor in the region.

If the handler needs another namespace, put `global using MyCompany.Approvals;` in a file of your own
in that project: usings at the top of a generated file are rewritten.

Only bespoke handlers have a `services` region. Give a CRUD operation extra services by leaving it to
the generated handler and adding a bespoke command for what is different.

## Add a database constraint of your own

With EF Core, every entity has a configuration class (`Configurations/<Entity>Configuration.cs`, in the
Infrastructure project or the `Persistence` folder). Its region runs last and is kept on every `apply`:

```csharp
// <architect:region name="configuration">
builder.HasIndex(x => new { x.EquipmentId, x.StartDate });
builder.ToTable(t => t.HasCheckConstraint("CK_Booking_Dates", "\"EndDate\" >= \"StartDate\""));
// </architect:region>
```

Add an EF Core migration afterwards. What EF Core can't describe goes in the migration itself. (For overlapping
bookings you don't need this: `noOverlap` in the spec adds the check, the constraint and its migration, see
[no overlapping periods](spec-reference.md#no-overlapping-periods).) For example, a PostgreSQL exclusion
constraint written by hand:

```csharp
migrationBuilder.Sql("""
    CREATE EXTENSION IF NOT EXISTS btree_gist;
    ALTER TABLE "Bookings" ADD CONSTRAINT "EX_Bookings_NoOverlap"
        EXCLUDE USING gist ("EquipmentId" WITH =, daterange("StartDate", "EndDate", '[]') WITH &&);
    """);
```

A request that breaks a unique, foreign key, check or exclusion constraint gets 409 Conflict, with every
database. The response doesn't name the constraint; the log does. A solution created by an older version
answers 500 until you [change its exception handler](troubleshooting.md#building-and-running-the-generated-solution).

## Recover code from a removed feature

When you remove something with `--allow-removals`, any file whose region you edited is copied to
`.architect/removed/` with its original path. Copy what you need out of there. Sample:
[flow-evolve-spec](../../samples/flow-evolve-spec/) step 3.

## Try a change without touching my solution

Apply the edited spec into a scratch folder and compare:

```bash
architect-luna apply shop.yaml -o /tmp/preview
diff -r -x bin -x obj ShopApi /tmp/preview/ShopApi
```

Or commit first, apply, and use `git diff` / `git checkout .` to inspect or undo.

## Bring an older solution under a spec

```bash
cd MyOldSolution
architect-luna spec export          # writes architect.yaml
architect-luna apply architect.yaml # should report that it already matches
```

Sample: [flow-cli-to-spec](../../samples/flow-cli-to-spec/).
