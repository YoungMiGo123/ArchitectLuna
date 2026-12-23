# Plan 021: No overlapping periods (`noOverlap`)

- **Status:** Done
- **Complexity:** L (spec format and model change, a new file under `ArchitectLuna.Core/Generation/`, every provider, migrations)
- **Author:** Claude (Opus 5.5), Sprint 4 track A, at Martin's ask
- **Date started:** 2026-12-23
- **Checklist used:** none fits a new spec key end to end; `template-change.md` for the generated output

## Summary

Story 8.1 (PRD FR44). Double bookings were only preventable with hand-written database code (the
cookbook's exclusion constraint). After this change an entity says
`noOverlap: { from: StartsAt, to: EndsAt, per: MachineId }` and every generated solution refuses a
create or update whose period overlaps another row's (409, naming that row), and keeps refusing under
load: of many simultaneous requests for the same period exactly one succeeds, with every provider that
stores data.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | `Model/NoOverlapModel.cs` and `EntityModel.NoOverlap` (model.yaml, omitted when null); spec: `EntitySpec.NoOverlap`, `SpecDefinition.NoOverlap`, loader, schema, writer, exporter, diff; `ModelValidator` checks with line and column (`SpecModelErrors`); `Generation/NoOverlap.cs` renders the checks, the lock key, the index name and the PostgreSQL SQL. |
| `ArchitectLuna.Templates` (`.sbn` files) | None. |
| `ArchitectLuna.Adapters.Mediator` / `.Wolverine` | None: the providers' handler bodies carry it. |
| `ArchitectLuna.Persistence.EfCore` | Checks in Create/Update. PostgreSQL: an index named `EX_<Table>_NoOverlap[EndTaken]` on (per, from, to). SQL Server: a plain index, `RunLockedAsync` on the DbContext (and its interface) only when an entity needs it, and the handler body inside it. |
| `ArchitectLuna.Persistence.Marten` | Checks; the session begins a transaction and takes `pg_advisory_xact_lock(hashtextextended('<Entity>:<per>', 0))` first. |
| `ArchitectLuna.Persistence.InMemory` | Checks inside `lock (typeof(<Entity>))`. |
| `ArchitectLuna.Cli` | `EfMigrations.ExclusionConstraints`: in a new migration on PostgreSQL, CreateIndex/DropIndex/RenameIndex of that index become the SQL that adds or drops the constraint. Guide. |
| `ArchitectLuna.Ui` | None. |
| Tests | `Template.Tests/NoOverlapTests.cs` (26), `Core.Tests/Spec/SpecModelErrorsTests.cs` (3 more lines). |
| Docs / samples | Spec reference, cookbook, known limits, guide, skill, schema; new sample `samples/equipment-rental`. |

## Design decisions

- **The spec key.** `noOverlap: { from, to, per?, endTaken? }` on the entity, one rule per entity. `endTaken`
  answers the story's "does the end count as taken": `false` (default) is `[from, to)`, so back-to-back
  bookings are fine; `true` is `[from, to]`, for whole days. An optional `to` means no end. `per` is optional
  (every row compared) and must be a required single value. `from`/`to` are `DateOnly`, `DateTime` or
  `DateTimeOffset`, the same type, not readOnly. Rejected: a list of rules, or numbers as periods (no story).
- **The check in every provider.** Create and Update first answer 400 for a backwards (or, half-open, empty)
  period, then look for the first live row of the group that overlaps and answer 409 naming it and its
  period. The comparison is `x.From < end && from < x.To` (`<=` when the end is taken), with an empty end
  read as the type's largest value (UTC for `DateTime`), so EF Core and Marten get plain SQL.
- **The guarantee, per provider** (the story leaves Marten and SQL Server to this plan):
  - *EF Core on PostgreSQL:* an exclusion constraint, `EXCLUDE USING gist ("MachineId" WITH =,
    tstzrange("StartsAt", "EndsAt", '[)') WITH &&) WHERE (NOT "IsDeleted")`, with `btree_gist`. The loser of
    a race gets 23P01, which the generated exception handler already answers with 409.
  - *SQL Server:* no such constraint. The check and the save run in one transaction holding
    `sp_getapplock` on `<Entity>:<per>`, through the execution strategy (which forbids a transaction of its
    own otherwise). In the DbContext (`RunLockedAsync`), because Application only references EF Core, not
    Relational. Rejected: a trigger (a second migration mechanism) and SERIALIZABLE (deadlocks, 500s).
  - *Marten:* documents have no constraint; a transaction-scoped advisory lock on the same key, released when
    `SaveChangesAsync` commits.
  - *In-memory:* a lock in the process.
- **How the constraint reaches a migration.** EF Core has no exclusion constraints, and a change it can't see
  adds no migration (`has-pending-model-changes`). So the configuration declares an ordinary index under the
  constraint's name, which makes EF Core add a migration whenever the rule appears, changes group or goes;
  `apply` then rewrites that index's CreateIndex into the constraint (which brings its own gist index under
  the same name), DropIndex into DROP CONSTRAINT, and a rename between `..._NoOverlap` and
  `..._NoOverlapEndTaken` into drop plus add. A rename that only follows a table rename stays a rename
  (PostgreSQL renames the constraint with its index). Rejected: an annotation plus a custom migrations SQL
  generator in every solution (EF Core internals, design-time service replacement).
- **SQL that needs only the migration's text.** The constraint SQL looks up the column type (`date`,
  `timestamp`, `timestamptz` → `daterange`, `tsrange`, `tstzrange`) and whether the table has `IsDeleted`
  when it runs, so the Down of a removal can add it back without the old model. Before adding it, it refuses
  with a message naming the table, the fields and the group when rows are backwards or already overlap;
  migrations run in a transaction, so nothing changes.

## Invariant check

- [x] Adapter parity preserved: the bodies come from the providers, the same for both adapters.
- [x] Core stays framework-free: `NoOverlap` emits text.
- [x] Adapters do no file I/O; the migration rewrite is in the CLI, beside the existing rename rewrite.
- [x] Protected regions survive regeneration: the checks are part of the generated handler body region.
- [x] `HandlerBinding` single-dependency cap respected: no new dependency (SQL Server's lock is on the context).
- [x] Template gotchas: no template changed.

## Steps

1. **Spec and model** — model, spec records, definition, loader, schema, writer, exporter, diff, validator,
   error locations — verify: Core.Tests, `NoOverlapTests` (round trip, diff, schema, mistakes, unknown key).
2. **Checks** — `NoOverlap.Checks` in the three providers — verify: `NoOverlapTests`.
3. **Guarantees** — in-memory lock, Marten advisory lock, SQL Server `RunLockedAsync`, PostgreSQL index and
   migration rewrite — verify: `NoOverlapTests`; generated solutions run against real databases.
4. **Docs and sample** — spec reference, cookbook, known limits, guide, skill, schema; `samples/equipment-rental`.

## Test plan

- `Template.Tests/NoOverlapTests.cs`: checks for 2 adapters × 4 providers; each provider's guarantee; the
  SQL Server DbContext member only when needed; the PostgreSQL index; `endTaken` both ways; a required end
  and no group; model file, export and diff; schema; mistakes; the migration rewrite (create, drop, rename).
- `Core.Tests/Spec/SpecModelErrorsTests.cs`: a wrong field, mismatched types and an optional `from` name their line.
- Manual, against real databases (PostgreSQL 17, SQL Server 2022 in Docker): in-memory, EF Core + PostgreSQL,
  Marten, EF Core + SQL Server (Clean Architecture/Mediator/controllers and vertical slice/Wolverine/minimal
  API) each answered: 201 for 1-5; 201 back to back 5-7; 409 naming the row for 4-6; 201 on another machine;
  400 backwards; open end blocks a later booking (409); update into an overlap 409, within itself 200; a
  soft-deleted booking frees its period; 20 and then 3 × 30 simultaneous requests for one period → exactly one
  201 each time. Marten without its lock gave 17, 13 and 3 successes out of 30, so the test can fail.
- Migration on PostgreSQL: a solution grown from no rule to the rule with overlapping rows stopped with
  "Bookings has rows whose StartsAt to EndsAt periods overlap for the same MachineId, ..." and left the
  database at the previous migration; after deleting one row it went through; `database update Initial`
  dropped the constraint again.
- `samples/equipment-rental` (DateOnly, `endTaken: true`): `daterange(..., '[]')` constraint; a rental until the
  5th blocks one from the 5th, not one from the 6th; 20 at once → one 201.

## Out of scope

- Periods of numbers, several groups, overlaps across entities, capacity ("at most N at once").
- A `to` type change after the constraint exists (drop and add it by hand).
- A database constraint for SQL Server and Marten (they rely on the generated handlers' lock).

## Outcome (fill in at delivery)

- Shipped on branch `claude/project-thread-kt5ma0` (see the sprint record for the commit).
- Deviation: none from the story; the plan chose locks for SQL Server and Marten.
