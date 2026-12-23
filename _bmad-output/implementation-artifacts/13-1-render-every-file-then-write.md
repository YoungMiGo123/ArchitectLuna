# Story 13.1: Render every file, then write

Status: done

## Acceptance Criteria

See Story 13.1 in `../planning-artifacts/epics.md` (Epic 13) — kept there as the single source.

## Tasks / Subtasks

- [x] Plan all files, render all, then write
- [x] A failing template writes nothing and names the template and entity
- [x] Tests for a failing template mid-way

## Dev Notes

- Design and direction: `docs/plans/018-csharp-production-ready.md`.
- Sprint 5, track D (`sprint-5.md`): moved from C, it is the first step of the pack engine (plan 019).
- Follow `AGENTS.md` invariants; an existing solution that doesn't set a new key is unchanged by `apply` unless the PR says so.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

Render every file in memory first: `apply` calls `GenerationRunner.Produce` before scaffolding, `Run` renders before its first write; `TemplateRenderException` names pack, file, line, variable and the element (command/query/feature/entity). Tests: PackApplyTests (nothing written, not even the solution folder; existing files untouched).

### File List

src/ArchitectLuna.Cli/Scaffolding/{SpecApplier,GenerationRunner,SpecPlanner}.cs, src/ArchitectLuna.Templates/TemplateCatalog.cs

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
| 2026-12-23 | Moved to Sprint 5 track D (pack foundation) |
| 2026-12-23 | Done (plan 020, packs foundation PR) |
