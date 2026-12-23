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

## Links between entities are checked, not navigable

`references: Customer` on a `Guid` field makes Create and Update check that the customer exists, blocks
deleting a row others still use (409), adds a foreign key with EF Core, and makes the field a filter on the
entity's list (`GET /api/v1/vehicles?customerId=...`). Marten gets the checks but no foreign key. There are no
navigation properties, nested routes (`/customers/{id}/vehicles`) or cascades: joins and cascades go in
handler regions.

## `noOverlap` is about time, within one table

`noOverlap` compares `DateOnly`, `DateTime` or `DateTimeOffset` periods of one entity, grouped by at most one
field. Numbers, several groups, overlaps across two entities, or "at most N at once" are yours to write, in a
handler region and (EF Core) the configuration region plus a migration. Only EF Core on PostgreSQL gets a
database constraint; SQL Server and Marten rely on a lock taken by the generated Create and Update, so a row
written another way (SQL by hand, a bespoke handler that doesn't take the lock) isn't checked. In-memory's lock
is per process. A solution from before the Migrations project (no migrations) gets the check but not the
constraint. Changing the type of `from` or `to` later needs the constraint dropped and added by hand.

## No collections as field types

A field's type is written into C# as given, so `List<string>` or a class of your own would need the
database provider to store it, and the tool doesn't arrange that. For a fixed set of values, use
[`type: enum`](spec-reference.md#enums).

**Workaround:** for a list, make it its own entity in the same feature (`OrderLine` with `OrderId`, as in the
ecommerce sample).

## Bespoke commands and queries are placeholders

Only CRUD handlers get working code. A bespoke handler throws `NotImplementedException` until you
write its region. That's by design: the tool can't know what "approve" or "transfer" means.

They do get the same storage as CRUD handlers: the stub opens the store, `DbContext` or Marten
session for you. For another service, use the handler's `services` region (extra parameters with
Wolverine, the constructor with Mediator). For another namespace, put a `global using` in a file of
your own. CRUD handlers have no `services` region: move logic that needs one to a bespoke command.

A bespoke query returns what its `returns` says: an entity, or a list of fields, alone, as a
`collection` or `paged`. Without `returns` the result repeats the parameters. A bespoke command takes
`returns` and `collection` too; without it, it returns the id it acted on (`VoidInvoiceResult(Guid Id)`).

## Only handler bodies and EF Core configurations are protected

Edits anywhere else in a generated file are overwritten by the next `apply` (`plan` names the files, and
`apply` keeps a copy in `.architect/overwritten/`). You can't, through
the spec, add an attribute to one endpoint, a property to a response, or a method to an entity
class.

Indexes and constraints are the exception: each EF Core entity configuration has a region for them (see
[the cookbook](cookbook.md#add-a-database-constraint-of-your-own)).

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

## `on-generate` needs a reachable database

`database.applyMode: on-generate` runs the Migrations project after each `apply`. If the database
can't be reached that is a warning, not an error, and the database stays as it was.

## Renames keep data only with `renamedFrom`

A field or entity renamed with `renamedFrom` keeps its column or table and its rows. Any other rename (a feature,
command or query, or a field or entity without `renamedFrom`) is a removal plus an addition, so the EF Core migration
drops the old column or table, and `apply` asks for `--allow-removals`. An entity can only be renamed within its
feature; to move it, rename it first, then move it in another apply. With Marten, a renamed entity's documents stay in
the old table (`mt_doc_<old name>`): copy them over yourself if you need them.

## Things you can only check by building

Field types and rules are copied into C# as written. `validate`, `plan` and `apply` warn about a type or
rule name they don't know, but they can't check a rule's arguments, or whether a type of your own exists. Run `dotnet build` after each
apply (or let your agent do it).

## `.NET 11`

`framework: net11.0` is accepted and its package versions are pinned, but it hasn't been proven
by the sample gallery, which runs on .NET 10.

## The UI doesn't know about specs

`src/ArchitectLuna.Ui` edits `.architect/model.yaml` directly. Changes made there are removals
or additions relative to your spec; run `spec export --force` afterwards to bring the spec up to
date.
