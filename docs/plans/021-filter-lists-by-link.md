# Plan 021: Filter lists by a link

- **Status:** Done
- **Complexity:** L (a new file under `ArchitectLuna.Core/Generation/`; spans both adapters, four providers and both API styles)
- **Author:** Claude (Opus 5.5), Sprint 4 track A, at Martin's ask
- **Date started:** 2026-12-23
- **Checklist used:** `docs/workflow/checklists/template-change.md` (no `.sbn` changed, but its checks apply to the generated output)

## Summary

Story 9.3 (plan 017, gap 6). Building `samples/auto-workshop` needed two hand-written queries,
`ListVehiclesForCustomer` and `ListJobsForVehicle`, only to list the rows that point at one record. After
this change every field with `references` is also an optional filter on its entity's paged list:
`GET /api/v1/vehicles?customerId=<id>` lists one customer's vehicles, with paging and the count of what
matches, and filters combine. No hand-written code, no new route.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | New `Generation/ListFilters.cs` (which fields filter a list, their message type, the C# that applies them). `ModelValidator`: a link can't be named `Page` or `PageSize`. `SpecDefinition`: the `references` description. |
| `ArchitectLuna.Templates` (`.sbn` files) | None. The message template already renders trailing optional parameters (`= null`). |
| `ArchitectLuna.Adapters.Mediator` | `GenerateQuery`: a CRUD list's message gets one `Guid? <Link> = null` per link, after `Page` and `PageSize`. |
| `ArchitectLuna.Adapters.Wolverine` | The same, word for word (invariant 1). |
| `ArchitectLuna.Persistence.EfCore` / `.Marten` / `.InMemory` | The paged GetAll body narrows its query by each filter sent, before it counts and pages. An entity without links keeps today's body. |
| `ArchitectLuna.Cli` (commands, registries, scaffolder) | Guide text only. |
| `ArchitectLuna.Ui` | None. |
| Tests | `Template.Tests/ListFilterTests.cs` (37 cases: 2 adapters × 4 providers × 2 API styles, routes unchanged, binding, soft delete, local-name clash). |
| Docs / samples | Guide, `docs/guide/spec-reference.md`, `docs/guide/known-limits.md`, skill, schema; AutoWorkshop round 6 drops its two hand-written list queries; generated samples regenerated. |

## Design decisions

- **Filters are not `QueryModel.Params`.** Params drive route inference, so making the links params would
  have moved `GET /vehicles` to a route of its own. Like `Page`/`PageSize` they are query-string only, so
  no route changes and `EndpointList`, `plan` and route-collision checks are untouched. (Plan 017 expected a
  route-inference change; this way there isn't one.)
- **Derived, not stored.** The filters come from the entity's `references` fields when the list is
  generated, so `.architect/model.yaml` doesn't change shape and existing solutions get them on their next
  `apply` with nothing to migrate. Rejected: a `Filters` list on `QueryModel`, which would need a model
  version and keeping it in step with the fields.
- **Always optional, typed `Guid?`.** Whether the link is required or not, leaving the filter out lists
  everything, as before. One `if (message.X is { } x) query = query.Where(x => x.X == x)` per filter keeps
  the SQL to the filters actually sent (EF Core and Marten), instead of `@p IS NULL OR ...`.
- **Only CRUD lists.** A bespoke `paged` query keeps exactly the params it declares.
- **Binding needs nothing new.** Minimal API binds the message with `[AsParameters]` and controllers with
  `[FromQuery]`, so a new optional record parameter is read from the query string in both styles.

## Invariant check

- [x] Adapter parity preserved: both adapters add the same fields through the same `ListFilters` helper.
- [x] Core stays framework-free: `ListFilters` emits text; no provider types.
- [x] Adapters do no file I/O.
- [x] Protected regions survive regeneration: the list's handler body is generated, not a region.
- [x] `HandlerBinding` single-dependency cap respected: no new dependency.
- [x] Template gotchas: no template changed.

## Steps

1. **Core helper and validation** — `ListFilters.cs`, `ModelValidator.cs` — verify: Core.Tests.
2. **Adapters** — `MediatorAdapter.GenerateQuery`, `WolverineAdapter.GenerateQuery` — verify: `ListFilterTests`.
3. **Providers** — EF Core, Marten, in-memory paged bodies — verify: `ListFilterTests`; generate and build
   one solution per provider; run them and list with and without filters.
4. **Docs and sample** — guide, spec reference, known limits, skill, schema; AutoWorkshop round 6;
   `samples/regenerate.sh`.

## Test plan

- `Template.Tests/ListFilterTests.cs`: the message and handler for every adapter × provider × API style;
  routes identical with and without links; `[AsParameters]`/`[FromQuery]` binding; Marten keeps its
  soft-delete filter; an entity without links keeps today's body; a link named like a local.
- Manual: four generated solutions (mediator/in-memory/minimal API, wolverine/marten/controllers,
  mediator/efcore-postgres/controllers, wolverine/efcore-sqlserver/minimal API) build; the first three
  ran against PostgreSQL 17 (in-memory needs none) and answered: all 3 vehicles; `?customerId=` 2 and 1;
  `?mechanicId=` 1; both filters 0; `?customerId=&page=2&pageSize=1` total 2, one item; `?customerId=nope` 400.
- AutoWorkshop's recipe (round 6) checks the filters are on both lists and that the solution builds.

## Out of scope

- Filters on other fields (enums, dates, text search) and sorting: a list query of your own still does those.
- Nested routes (`/customers/{id}/vehicles`).
- SQL Server at runtime (Sprint 4 track C); its output builds.

## Outcome (fill in at delivery)

- Shipped on branch `claude/project-thread-kt5ma0` (see the sprint record for the commit).
- Deviation: no route-inference change was needed (see Design decisions).
