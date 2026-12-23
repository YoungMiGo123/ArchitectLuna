# Story 9.10: Rename an entity and keep its table

Status: done

## Story

As a developer, I want to rename an entity without losing its rows, so that a better name doesn't cost data.

## Acceptance Criteria

See Story 9.10 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [x] `renamedFrom` on entities (loader, schema, writer, diff with `renamed`)
- [x] EF Core: `RenameTable` (and PK, indexes, FKs) in Up and Down, by renaming the entity in the model snapshot first
- [x] Links follow the new name (an old name in `references`/`returns` is an error that says what to write)
- [x] Hand-written regions move to the renamed files (`files.moved`), old files kept in `.architect/removed/`
- [x] Marten behaviour documented

## Dev Notes

- Plan 017, gap 13. Builds on 9.5 (`renamedFrom` on fields, `EfMigrations.RenameColumns`).
- Sprint 4, track B (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track B thread)

### Completion Notes

Design and outcome: `docs/plans/017-evolving-a-solution-safely.md`, section *Sprint 4, track B*. Proven on
PostgreSQL 16: rows, keys, indexes and the foreign key to the renamed table kept; hand-written handler code
moved; API answered with the old rows. SQL Server migration generated (Up and Down), not run (story 10.1).

### File List

- `src/ArchitectLuna.Core/Spec/{SolutionSpec,SpecDefinition,SpecLoader,SpecWriter,SpecSchema,SpecModelBuilder,SpecDiff,SpecModelErrors}.cs`
- `src/ArchitectLuna.Core/Model/EntityModel.cs`, `src/ArchitectLuna.Core/Validation/ModelValidator.cs`
- `src/ArchitectLuna.Core/Manifest/RenamedFiles.cs` (new), `ManifestPruner.cs`, `ProtectedRegions/ProtectedRegionMerger.cs`
- `src/ArchitectLuna.Cli/Scaffolding/{EfMigrations,GenerationRunner,SpecApplier,SpecPlanner,AgentFiles}.cs`, `Output/SpecReports.cs`
- Guide, `AGENTS.md`, skill, `docs/guide/{spec-reference,known-limits}.md`, schema
- Tests: `EntityRenameTests`, `RenamedFilesTests`, `EntityRenameApplyTests`, `RenameTableTests`, `SchemaChangeWarningTests`

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
| 2026-12-23 | Done (Sprint 4, track B) |
