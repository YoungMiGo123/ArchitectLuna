# Story 9.12: Faster smoke test

Status: done

## Story

As a developer, I want the generated smoke test to finish in seconds, so that `dotnet test` stays quick with no database running.

## Acceptance Criteria

See Story 9.12 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [x] Find what waits (the database readiness check) and skip or shorten it in the test host
- [x] Template tests for the change; regenerate samples

## Dev Notes

- Plan 017, gap 12 (~60 s today).
- Sprint 4, track C (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track C thread)

### Completion Notes

The wait was not in the test host: the startup schema check and the readiness health check called `Database.CanConnectAsync`, which runs through `EnableRetryOnFailure` and retried for about a minute with nothing listening. Both now try once (`DatabaseSchemaCheck.CanConnectNowAsync`, raw connection open, no execution strategy). Fresh efcore-postgres solution: Api.Tests 58 s → 1 s; AutoWorkshop the same; Marten was already ~1 s. A side effect: `/health/ready` with the database down answers at once instead of after a minute. Checked healthy against real SQL Server (story 10.1).

### File List

- `src/ArchitectLuna.Persistence.EfCore/EfCorePersistenceGenerator.cs`
- `tests/ArchitectLuna.Template.Tests/VerticalSlice/ProductionFoundationTests.cs`
- `generated-samples/AutoWorkshop`, `generated-samples/CatalogService` (regenerated); `tests/golden/` refreshed (only these two files change)

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
| 2026-12-23 | Done (Sprint 4, track C) |
