# Story 9.11: Column size from maximum length

Status: done

## Story

As a developer, I want `MaximumLength(n)` to size the column, so that the database enforces what the validator checks.

## Acceptance Criteria

See Story 9.11 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [x] EF Core `HasMaxLength(n)` from the rule (`MaximumLength(n)`, `Length(n)`, `Length(min, n)`, defaults too), both providers
- [x] Warning `column-shortened` when an existing field gets a limit or a shorter one
- [x] Regenerate samples

## Dev Notes

- Plan 017, gap 14. Changes the migration for every existing solution with `MaximumLength`: call it out in the PR.
- Sprint 4, track B (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track B thread)

### Completion Notes

`varchar(n)` on PostgreSQL (checked on a live database), `nvarchar(n)` on SQL Server (generated migration).
Changes the migration of every existing EF Core solution with a maximum length: its next `apply` adds a
migration that sizes those columns.

### File List

- `src/ArchitectLuna.Core/Generation/ColumnSizes.cs` (new), `src/ArchitectLuna.Persistence.EfCore/EfCorePersistenceGenerator.cs`
- `src/ArchitectLuna.Cli/Scaffolding/SpecApplier.cs` (`ColumnSizeWarnings`), `Output/CliOutput.cs` (`column-shortened`)
- Guide, `docs/guide/spec-reference.md`; regenerated samples
- Tests: `ColumnSizesTests`, `ColumnSizeTests`, `SchemaChangeWarningTests`

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
| 2026-12-23 | Done (Sprint 4, track B) |
