# Known limits and workarounds

What ArchitectLuna doesn't do yet, and how to get the result anyway. Planned work is tracked in
[`docs/ROADMAP.md`](../ROADMAP.md).

## Switching adapter, persistence or layout

`adapter`, `persistence`, `architecture`, `apiStyle`, `framework`, `solutionFormat` and the
solution name are fixed once a solution exists; `apply` refuses a spec that changes them.

**Workaround:** apply the edited spec into a new folder, then move your code across. Only the
handler regions and your own files carry custom code, so the move is mechanical:

```bash
architect-luna apply shop.yaml -o ../shop-v2      # spec now says persistence: efcore-postgres
```

then copy each handler's region body and your own files from the old solution into the new one.
Region bodies written for one persistence option usually need small changes for another (for
example `store.Save(...)` becomes `dbContext.Add(...)` plus `SaveChangesAsync`): compare with the
generated CRUD handlers in the new solution.

## No relationships between entities

There are no navigation properties, foreign keys or nested resources. Reference other entities
by id (`CustomerId: Guid`) as every sample does. Joins, "does this customer exist" checks and
cascades go in handler regions.

## No enums or collections as field types

A field's type is written into C# as given, so `List<string>` or your own enum type would need
that type to exist and the database provider to store it, and the tool doesn't generate either.

**Workaround:** use `string` for a fixed set of values and restrict it with a rule, as the
fintech-ledger sample does:

```yaml
- name: Type
  type: string
  rules: ['Must(t => t is "Asset" or "Liability").WithMessage("Type must be Asset or Liability.")']
```

For a list, make it its own entity in the same feature (`OrderLine` with `OrderId`, as in the
ecommerce sample).

## Bespoke commands and queries are placeholders, with fixed result shapes

Only CRUD handlers get working code. A bespoke handler throws `NotImplementedException` until you
write its region. That's by design: the tool can't know what "approve" or "transfer" means.

Bespoke handlers also get **no dependencies**: CRUD handlers receive the storage object (the
in-memory store, the `DbContext` or Marten's session), bespoke ones receive nothing, and their
constructor (Mediator) or parameter list (Wolverine) is outside the protected region. So code in
a bespoke region can't read or write data or call your services.

The result types can't be shaped from the spec either:

| Operation | Generated result | Example |
|---|---|---|
| bespoke command | the id it acted on | `VoidInvoiceResult(Guid Id)` |
| bespoke query | a single record that repeats its params | `SearchInvoicesResult(Guid CustomerId)` |

A query that should return a list of invoices therefore can't, and the result files are
generated files, so editing them is undone by the next `apply`.

**Workarounds:**

- For anything that reads or writes data, write that operation yourself in your own files (next
  bullet but one) rather than in the spec.
- For filtering lists, the entity's own `GetAll` endpoint is already paged; filter in its handler
  region if the filter is fixed.
- For a real search or report, write that query yourself in your own files instead of the spec:
  copy the generated query's folder (query, handler, result, response, endpoint) under a new
  name such as `SearchInvoicesV2`, change the result to what you need, and leave it out of the
  spec. The tool never touches files it didn't generate.
- Return what you can through the existing record in the meantime, and track the gap: declaring
  result fields in the spec is a natural next feature.

## Only handler bodies are protected

Edits anywhere else in a generated file are overwritten by the next `apply`. You can't, through
the spec, add an attribute to one endpoint, a property to a response, or a method to an entity
class.

**Workarounds:** put extra code in your own files (new classes, `partial` classes you declare
yourself, extension methods); put response shaping in the handler region; if every file needs a
change, [change the template](extending-templates.md).

## No per-project template overrides

Templates are compiled into the tool. A team that wants a different house style edits the
templates in this repository and installs its own build. See
[extending templates](extending-templates.md).

## No authentication or authorization

Generated endpoints are open. `IUserContext` (backed by the HTTP user) exists for handlers to
use. **Workaround:** add authentication in the scaffolded `ApiDependencyInjection.cs` and
`MiddlewareExtensions.cs` (written once, yours to edit), and require it everywhere with a
fallback policy:

```csharp
services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
```

## Classic `.sln` files are not repeatable

`solutionFormat: sln` gets random project ids each time a solution is *created*, so two fresh
solutions from one spec differ in those lines. Applying to an existing solution doesn't touch
them. `.slnx` (the default) has no ids. `samples/regenerate.sh` ignores the ids when it compares.

## `on-generate` needs migrations and `dotnet-ef`

`database.applyMode: on-generate` runs `dotnet ef database update`, which needs the `dotnet-ef`
tool, at least one migration, and a reachable database. Missing any of these is a warning, not an
error, and leaves the database as it was. For local work, `on-startup` is simpler.

## Clean Architecture with EF Core + PostgreSQL needs one package pin to start

A package-version mismatch makes these solutions fail at startup with `Could not load file or
assembly 'Microsoft.EntityFrameworkCore.Relational, Version=10.0.16.0'`. They build and their
generated tests pass, so only running against a database shows it. The fix is one command in the
solution; see [troubleshooting](troubleshooting.md#building-and-running-the-generated-solution) for it. The
[clinic-booking sample](../../samples/clinic-booking/) shows the problem until the tool is fixed.

## Things you can only check by building

Field types and rules are copied into C# without being checked, so a typo in either shows up as
a compile error in the generated code rather than an `apply` error. Run `dotnet build` after each
apply (or let your agent do it).

## `.NET 11`

`framework: net11.0` is accepted and its package versions are pinned, but it hasn't been proven
by the sample gallery, which runs on .NET 10.

## The UI doesn't know about specs

`src/ArchitectLuna.Ui` edits `.architect/model.yaml` directly. Changes made there are removals
or additions relative to your spec; run `spec export --force` afterwards to bring the spec up to
date.
