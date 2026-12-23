# Plan 017: Evolving a solution safely (the AutoWorkshop gaps)

- **Status:** Done (gap 6 moved to the backlog, story 9.3)
- **Complexity:** L (changes under `ArchitectLuna.Core/Generation/`, the spec format and migrations)
- **Author:** Claude (Opus 5.5), at Martin's ask
- **Date started:** 2026-12-23
- **Checklist used:** `docs/workflow/checklists/template-change.md` (Track A), none (Tracks B and C)

## Summary

Martin asked for a sample built from scratch with ArchitectLuna alone (EF Core, PostgreSQL, .NET 11,
run through the Aspire AppHost) and then grown the way a team grows a real API: new entities, new
and changed fields, links between entities, database changes. Creating the solution worked first
time. Growing it did not: every round broke the build or the database in a way the tool didn't warn
about. This plan lists what broke, ranked, and fixes it in three parallel tracks. The sample itself
(`samples/auto-workshop`) becomes the regression test for the whole story.

## What was done (the exercise)

1. `spec init`, then four feature files: Customers, Vehicles (`references: Customer`), ServiceJobs
   (`references: Vehicle`, an enum `Status` with a default, `readOnly` fields, `StartJob`/`CompleteJob`
   commands, `ListJobsForVehicle` query). `framework: net11.0`, `persistence: efcore-postgres`.
   `apply`, `dotnet build`, `dotnet test` passed. The AppHost started PostgreSQL in Docker, ran the
   Migrations project, then the API: CRUD, 400 for a missing customer, 409 for a duplicate email and
   for deleting a customer that still has vehicles all worked. Handler bodies written by hand in their
   regions worked.
2. Round 2: a Parts feature, a `JobPart` entity linking jobs and parts, `PreferredContact` enum with a
   default, `Phone` made required, `Vehicle.Year` from `int` to `short`, new required `Mileage` and `Vin`,
   and a query returning its own fields (`GetJobCost`).
3. Round 3: `Phone` renamed to `MobileNumber`, `Vehicle.Model` removed, a Mechanics feature and an
   optional `MechanicId` link on ServiceJob.

## The gaps, ranked

| # | Gap | Seen in | Track |
|---|---|---|---|
| 1 | **Hand-written handlers break on every entity change.** A bespoke operation with `returns: <Entity>` gets a positional result record; the handler builds it with `new XResult(e.Id, e.A, e.B, ...)`. Adding, removing or reordering a field changes the constructor, so every such handler stops compiling after `apply`. Round 2 broke 1 handler, round 3 broke 4. | rounds 2, 3 | A |
| 2 | **The migration is silently lost when the build fails.** `apply` builds the Migrations project to add the migration; a handler broken by gap 1 fails that build, `apply` still exits 0 with `ok: true` and no warning, and the next `apply` sees no change and never adds it. The database then lags the code. | rounds 2, 3 | B |
| 3 | **A field rename drops the column and its data.** There is no way to say "renamed"; it is a removal plus an addition, so the migration drops `Phone` and adds an empty `MobileNumber`. | round 3 | B |
| 4 | **Risky schema changes pass without a word.** `int` to `short` is flagged by EF Core as possible data loss, but `apply` reports `losesData: false`. A new required column, or a nullable column made required, silently fills existing rows with `''`/`0` (a customer with no phone got `""`, which its own `NotEmpty` rule rejects). | round 2 | B |
| 5 | **Number rules don't compile on `short`/`byte`/`float`.** `InclusiveBetween(1950, 2100)` on a `short` field fails with CS1929 (generic inference picks `int`). | round 2 | A |
| 6 | **No list-by-link.** Every `references` link needs a hand-written "list X for Y" query; `GET /api/v1/vehicles` can't filter by `customerId`. | round 1 | A |
| 7 | **No index for fields you search by.** Only `unique: true` gets an index; a foreign key gets one from EF Core, but `BookedFor` or `Status` can't. | round 1 | C |
| 8 | **`returns:` with fields is documented wrongly.** The guide shows `returns: ... or fields: [..]`; the loader wants `returns: [Name: Type, ...]`. | round 2 | C |
| 9 | **.NET 11 build warnings.** `NU1510` x3 in Infrastructure: `Microsoft.Extensions.*.Abstractions` package references are pruned on net11.0. | round 1 | C |
| 10 | **`spec init` has no `--framework`.** You must edit the file to get `net11.0`. | round 1 | C |
| 11 | **`apply`'s failure message dumps the whole build log**, warnings twice, instead of the errors. | rounds 2, 3 | B |
| 12 | **Smoke test takes ~60 s** with no database (it waits on the database check). | round 1 | fixed in Sprint 4 (Story 9.12): the checks try the database once |
| 13 | **Entity (table) rename** loses the table, like gap 3. | not tried | remains |
| 14 | **`MaximumLength` doesn't size the column** (`text`, not `varchar(n)`). | round 1 | remains |

## Tracks (run in parallel)

- **Track A, generation (gaps 1, 5, 6).** Result records for `returns: <Entity>` (CRUD and bespoke) get
  `static XResult From(Entity entity)` and `static Expression<Func<Entity, XResult>> Projection`, kept
  in step with the entity by the generator. Generated CRUD bodies and the bespoke stub's hint use them,
  so code written against them survives field changes. Number-rule arguments are cast to the field's
  type for `short`, `byte`, `sbyte`, `ushort`, `float`. The paged GetAll of an entity takes an optional
  query parameter per `references` field (`GET /vehicles?customerId=...`), every adapter and provider.
- **Track B, migrations (gaps 2, 3, 4, 11).** A failed migration is recorded in
  `.architect/pending-migration` and retried by the next `apply`; `apply` warns (`migration-not-added`)
  and `plan` says it is pending. `renamedFrom: <OldName>` on a field makes it a rename: no removal flag
  needed, the migration renames the column (EF's drop+add rewritten to `RenameColumn`), Marten and
  in-memory need nothing. `losesData` also turns true when EF Core says "may result in the loss of data";
  new required columns and nullable-to-required changes without a `default` are listed as warnings
  (`existing-rows-filled`) naming the value existing rows get. Errors only in failure messages.
- **Track C, small fixes (gaps 7 to 10).** `index: true` on a field (EF Core index, Marten index);
  guide and schema text for `returns:`; no pruned packages on net11.0; `spec init --framework`.

## Design decisions

- **From/Projection on the result, not on the entity.** The result lives in Application, the entity in
  Domain; a static factory on the result keeps Domain free of Application types. Rejected: Mapster or
  AutoMapper (a dependency and hidden mapping), named arguments in the stub (still breaks on removal).
- **Projection as an expression** so EF Core translates `.Select(XResult.Projection)` to SQL.
- **Rename by `renamedFrom`, not by guessing.** Guessing from "one field removed, one of the same type
  added" would rename when a person meant to drop. The key is removed from the spec by the person after
  the rename has been applied; leaving it is harmless (the old name no longer exists).
- **Rewrite EF's migration rather than generate our own.** EF still writes the migration and the
  snapshot; only the drop/add pair for a declared rename becomes `RenameColumn`.
- **Retry by marker, not by building on every apply.** A build per `apply` costs ~10 s; a marker file costs
  nothing.

## Invariant check

- [x] Adapter parity: From/Projection live in the shared `Record.cs.sbn`; filters in shared endpoint templates.
- [x] Core stays framework-free: Core only passes names; templates and providers render EF/Marten code.
- [x] Adapters do no file I/O.
- [x] Protected regions survive: no region moves; only region *defaults* change for new handlers.
- [x] `HandlerBinding` single dependency: unchanged.
- [x] Template gotchas: no new `.sbn` files planned.

## Test plan

- Template snapshot tests for the result factory, number casts and GetAll filters.
- Core tests for `renamedFrom`, `index`, the rename diff and the migration rewrite.
- `samples/auto-workshop`: a recipe that applies three spec versions with hand-written handlers, builds after each,
  and checks the migrations (rename is `RenameColumn`, nothing lost); added to the sample gallery test.
- Manual: the sample on .NET 11 through the AppHost against PostgreSQL, with data surviving each round.

## Out of scope

Entity rename (gap 13), column sizes (gap 14), the slow smoke test (gap 12), navigation properties.

## Outcome (fill in at delivery)

Shipped on branch `claude/project-thread-wzaxrf` (commits `5075076`, `3173885`, `5105519` and the sample
commit), merged to master by pull request.

- **Gap 1:** `ResultFactory` (Core) picks the entity; the shared `Record.cs.sbn` renders `From` and
  `Projection` for every result that is exactly an entity's Id and fields (bespoke `returns:` and CRUD
  GetById/GetAll), with every adapter and provider; `GenerationContext.EntityTypeNamespace` says where
  entities live (`Entities`, `Documents` for Marten, none for `persistence: none`). Generated CRUD
  bodies were left as they are, so no existing region goes stale.
- **Gap 2, 11:** `.architect/pending-migration`; warnings `migration-not-added` (apply) and
  `migration-pending` (plan, apply). Exit code stays 0: the solution was generated; the warning carries
  the next step. Messages keep the errors only, with paths relative to the solution.
- **Gap 3:** `renamedFrom` on entity fields (loader, schema, writer, diff with `renamed`, errors with line
  and column). `EfMigrations.RenameColumns` rewrites EF's drop and add into `RenameColumn` in Up and Down.
  Same type and default required. Marten: documents keep the old property (documented); no rewrite.
- **Gap 4:** `existing-rows-filled` (EF Core only, from the model diff, so `plan` shows it); `losesData`
  also follows EF Core's "may result in the loss of data".
- **Gap 5:** `DefaultValidationRules.CastNumbers`.
- **Gap 7:** `index: true` (EF Core `HasIndex`, Marten `Index`); none for a unique field or, in EF Core, a link.
- **Gap 8:** the guide's comment, and an error for `returns: { fields: ... }` that shows the list form.
- **Gap 9, 10:** `TargetFrameworks.IsInBox` (net11.0), `spec init --framework`, MCP `init_spec framework`.
- **Sample:** `samples/auto-workshop` (four rounds) and `generated-samples/AutoWorkshop` (committed).
  Verified through the AppHost on a fresh PostgreSQL: all four migrations ran, CRUD, links, the hand-written
  handlers and `GetJobCost` answered. In the exploratory run, a phone number survived the rename.
- **Deviation:** the three tracks ran one after another in one thread (parallel worktrees weren't
  available). Gap 6 (filter lists by a link) moved to story 9.3: it changes route inference for CRUD
  lists, both adapters, three providers and both API styles, and deserves its own plan.
- **Still open:** gaps 6, 12, 13, 14 (see the table). `RemovalMessageTests.Plan_AsksForTheFlag_*` fails in
  this sandbox on master too (console recording); not touched.

## Sprint 4, track B: gaps 13 and 14 (stories 9.10, 9.11)

Classified **L** (model-schema change, `Core/Generation`, every EF Core provider). Design written before the code.

### Gap 13: rename an entity and keep its table

- **Spec and model.** `renamedFrom: <OldName>` on an entity (loader, `SpecDefinition`, schema, writer;
  `EntityModel.RenamedFrom`, omitted when null). Same rule as fields: say the rename, never guess it.
- **Diff.** `SpecDiff.EntityRenames` pairs a new entity with the old one of that name in the *same feature*
  (a move to another feature stays a removal plus an addition; the error says to rename first, then move).
  `Renamed` gets `entity Customers.Customer -> Client`; nothing is removed or added. Fields and bespoke
  operations are compared with the old entity's links and results read through the renames, so
  `references: Client` / `returns: Client` that follow it are not changes. Errors (line and column through
  `SpecModelErrors`): renamedFrom an entity the feature doesn't have, or one in another feature, or a new name
  that already exists. `ModelValidator`: renamedFrom an entity that is still there, or its own name; a link or
  result that still names the old entity says `It was renamed to 'Client': write 'Client'.`
- **EF Core migration.** Rewriting EF's output (as `RenameColumns` does for fields) would mean rewriting
  `DropTable`/`CreateTable`, every index, the primary key and each foreign key that points at the table, in
  Up and Down. Instead, before the Migrations project is built, `EfMigrations.RenameEntitiesInSnapshot`
  changes the entity's type name in the model snapshot (`"Shop.Domain.Entities.Customer"` ->
  `...Client`, in `Entity(...)` and `HasOne(...)`), keeping `ToTable("Customers")`. EF Core then compares
  the renamed entity with itself and produces `RenameTable`, `DropPrimaryKey`/`AddPrimaryKey`,
  `RenameIndex` and the foreign keys to it, in Up and Down, on PostgreSQL and SQL Server. It only acts when the
  snapshot has the old name and not the new one, so it runs once; a snapshot rewritten for a migration that then
  couldn't be added is still true (the database has the old table) and the retry (gap 2) adds it. The
  migration is named `Rename<Old>To<New>`.
- **Hand-written code.** Every file of the entity gets a new path (`CreateCustomerHandler.cs` ->
  `CreateClientHandler.cs`). Without help, an edited old file would stay as a leftover, still compiled and
  naming deleted types. `RenamedFiles` (Core/Manifest) pairs each stale manifest path with the one new path
  that matches once the old name (singular or plural, as a word of a PascalCase name) is read as the new one
  on both sides (so a feature folder named after the entity matches either way). An edited old file is
  copied to `.architect/removed/`, its regions are written to the new path with the entity's name changed
  (`ProtectedRegionMerger.TransformRegions`: edited regions keep their known hash, so they stay edited and are
  reported stale for review; untouched ones get the hash of their new body, so they refresh), and its manifest
  entries move. Then the normal render merges over it. `plan` and `apply` list these (`files.moved`).
  Unedited old files are pruned as before. Code outside the renamed files that names the old classes is the
  person's to change (the build says where; `migration-not-added` covers a migration blocked by it).
- **Marten.** Documents stay in `mt_doc_<old>`; the guide says so. No `DocumentAlias` trick: it would hold
  only while `renamedFrom` stays in the spec.

### Gap 14: column size from the maximum length

- `ColumnSizes.MaxLength` (Core/Generation): the smallest of `MaximumLength(n)`, `Length(n)` and
  `Length(min, n)` among the rules the validator checks (`DefaultValidationRules.RulesFor`, so a currency's
  default `MaximumLength(3)` counts), for `string`/`string?` fields only (not enums).
- EF Core configuration: `builder.Property(x => x.Name).HasMaxLength(n)`, chained with the conversion and
  default where a field has them: `character varying(n)` on PostgreSQL, `nvarchar(n)` on SQL Server.
- Warning `column-shortened` (EF Core, `plan` and `apply`): an existing field gets a limit or a smaller one;
  the migration fails if a stored value is longer. A longer limit is no warning. `Tables()` includes the size,
  so solutions without a Migrations project get `database-needs-update`.
- **Every existing EF Core solution with a `MaximumLength` gets a migration on its next `apply`** that changes
  those columns from `text`/`nvarchar(max)` to sized ones. Values written through the API already fit.

### Tests

Core: `EntityRenameTests` (diff, errors, hints, loader/writer), `RenamedFilesTests` (token rename, pairing,
move, hashes), `ColumnSizesTests`. Template: `EntityRenameApplyTests` (plan and apply on a real folder, both
architectures, re-apply is a no-op), `RenameTableTests` (snapshot rewrite), `ColumnSizeTests` (both providers),
`SchemaChangeWarningTests` (column-shortened, entity rename keeps the existing-rows warnings, bad rename's line).

### Outcome

- Exploratory run on PostgreSQL 16 (net10.0, Mediator, Clean Architecture): a customer and a vehicle linked to
  it were created, then `Customer` was renamed `Client` while `FullName` went from 200 to 150 and `Email` got
  `MaximumLength(100)`. `plan` warned `column-shortened` twice and listed the hand-edited `CreateCustomerHandler`
  as moved; `apply` added `RenameCustomerToClient` (drop FK, drop PK, `RenameTable`, `RenameIndex`,
  `AlterColumn` x2, add PK, add FK). After the Migrations project ran, the table was `Clients` with the same row,
  `PK_Clients`, `IX_Clients_Email`, `FK_Vehicles_Clients_CustomerId`, `varchar(150)`/`varchar(100)`; the API
  served the old row, the hand-written lower-casing still ran in `CreateClientHandler`, the bespoke query
  still found the vehicle, and a 151-character name answered 400. A second `apply` changed nothing.
- `samples/auto-workshop` round 5 renames `Mechanic` to `Technician` (with a hand edit in `CreateMechanicHandler`
  and a new `MaximumLength(120)`); the recipe checks the migration (`RenameTable`, no `DropTable`, the renamed FK,
  `varchar(120)`), the moved hand edit and the build. On PostgreSQL 16 the committed solution was migrated to round
  4, a mechanic inserted, then migrated to round 5: the row is in `Technicians`, the API lists it, a 121-character
  name answers 400, and migrating back down to round 4 restores `Mechanics` with the row.
- SQL Server: an entity rename together with a field rename gives `RenameTable` + `RenameColumn` +
  `RenameIndex` and the PK/FK pair in Up and Down; `MaximumLength(200)` gives `nvarchar(200)`. Running it on SQL
  Server is story 10.1 (track C).
