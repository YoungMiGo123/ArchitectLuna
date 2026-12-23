# Story 8.1: No overlapping periods (`noOverlap`)

Status: done

## Story

As a developer, I want to say in the spec that two bookings of the same machine can't overlap, so that double bookings are impossible without writing database code.

## Acceptance Criteria

See Story 8.1 in `../planning-artifacts/epics.md` (Epic 8) — kept there as the single source.

## Tasks / Subtasks

- [x] Plan: `docs/plans/022-no-overlapping-periods.md` (the guarantee per provider; the end is free by default, `endTaken: true` takes it)
- [x] Spec key end to end (loader, schema, export, diff, guide, MCP serves guide and schema, sample `equipment-rental`)
- [x] Constraint or lock per provider (PostgreSQL exclusion constraint; SQL Server `sp_getapplock`; Marten advisory lock; in-memory lock)
- [x] Test with simultaneous requests (every provider, against real PostgreSQL and SQL Server)

## Dev Notes

- Requirements: `../planning-artifacts/prd.md`, Initiative 7 (FR44).
- Until then, the by-hand way for PostgreSQL is in `docs/guide/cookbook.md`.
- L per `docs/workflow/feature-workflow.md`: needs a plan in `docs/plans/` first.
- Sprint 4, track A (`sprint-4.md`): the same thread as 9.3, both change list and write paths per provider.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track A)

### Completion Notes

- `noOverlap: { from, to, per?, endTaken? }` on an entity: Create and Update answer 400 for a backwards period
  and 409 naming the overlapping row; soft-deleted rows and the row being updated don't count.
- Under load: 30 simultaneous requests for one period gave exactly one 201 with in-memory, EF Core + PostgreSQL,
  Marten and EF Core + SQL Server (both architectures). Marten without the lock let 3 to 17 through.
- PostgreSQL migration: exclusion constraint with `btree_gist`; existing overlapping rows stop it with a clear
  message and nothing changes; Down drops it.

### File List

- `src/ArchitectLuna.Core/Model/NoOverlapModel.cs` (new), `Model/EntityModel.cs`, `Generation/NoOverlap.cs` (new),
  `Spec/` (SolutionSpec, SpecDefinition, SpecLoader, SpecSchema, SpecWriter, SpecExporter, SpecDiff,
  SpecModelBuilder, SpecModelErrors), `Validation/ModelValidator.cs`
- `src/ArchitectLuna.Persistence.EfCore/EfCorePersistenceGenerator.cs`, `.Marten/MartenPersistenceGenerator.cs`,
  `.InMemory/InMemoryPersistenceGenerator.cs`, `src/ArchitectLuna.Cli/Scaffolding/EfMigrations.cs`
- `tests/ArchitectLuna.Template.Tests/NoOverlapTests.cs` (new), `tests/ArchitectLuna.Core.Tests/Spec/SpecModelErrorsTests.cs`
- Guide, spec reference, cookbook, known limits, skill, schema, `docs/plans/022-no-overlapping-periods.md`,
  `samples/equipment-rental/` (new)

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created (backlog) |
| 2026-12-23 | Proposed for Sprint 4, track A (ready-for-dev) |
| 2026-12-23 | Done on Sprint 4 track A (plan 022) |
