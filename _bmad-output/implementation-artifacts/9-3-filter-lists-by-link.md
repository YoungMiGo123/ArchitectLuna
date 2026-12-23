# Story 9.3: Filter lists by a link

Status: done

## Story

As a developer, I want an entity's list to filter by a linked record (`GET /vehicles?customerId=...`), so that I don't hand-write a "list X for Y" query for every link.

## Acceptance Criteria

See Story 9.3 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [x] Plan: `docs/plans/020-filter-lists-by-link.md` (no route-inference change was needed)
- [x] Optional query parameter per `references` field on the paged list
- [x] Tests per adapter and provider; AutoWorkshop uses it in place of its hand-written query (round 5)
- [x] Guide, schema, MCP (serves the guide and schema) and sample

## Dev Notes

- Plan 017, gap 6. Moved out of Sprint 3 because it changes route inference for CRUD lists.
- Sprint 4, track A (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track A)

### Completion Notes

- Every `references` field is an optional `Guid?` filter on its entity's CRUD list, after `Page` and `PageSize`;
  query string only, so no route changes. The handler narrows the query before it counts and pages.
- Proven by `ListFilterTests` (2 adapters x 4 providers x 2 API styles) and by running generated solutions
  (in-memory, EF Core + PostgreSQL, Marten + PostgreSQL): all, one filter, two filters, paging, a bad id (400).
- A link can't be named `Page` or `PageSize` (new validation error).
- AutoWorkshop round 5 drops `ListVehiclesForCustomer` and `ListJobsForVehicle`.

### File List

- `src/ArchitectLuna.Core/Generation/ListFilters.cs` (new), `src/ArchitectLuna.Core/Validation/ModelValidator.cs`,
  `src/ArchitectLuna.Core/Spec/SpecDefinition.cs`
- `src/ArchitectLuna.Adapters.Mediator/MediatorAdapter.cs`, `src/ArchitectLuna.Adapters.Wolverine/WolverineAdapter.cs`
- `src/ArchitectLuna.Persistence.EfCore/EfCorePersistenceGenerator.cs`, `.InMemory/InMemoryPersistenceGenerator.cs`,
  `.Marten/MartenPersistenceGenerator.cs`
- `tests/ArchitectLuna.Template.Tests/ListFilterTests.cs` (new)
- Guide, `docs/guide/spec-reference.md`, `docs/guide/known-limits.md`, skill, schema, `docs/plans/020-filter-lists-by-link.md`
- `samples/auto-workshop/` (round 5), `generated-samples/AutoWorkshop/`

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
| 2026-12-23 | Done on Sprint 4 track A (plan 020) |
