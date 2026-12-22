# Story 1.5: Export a spec from an existing project

Status: done

## Story

As a developer with a solution built from the old command chain, I want to export a spec from
its model, so that I can switch to the spec workflow.

## Acceptance Criteria

- **Given** a project, **when** I run `architect-luna spec export [path]`, **then** a spec is
  written (default `architect.yaml` in the solution root) containing the scaffold options, entity
  fields and rules, and only the bespoke (non-CRUD) commands and queries.
- **Given** an exported spec, **when** it is applied back to the same project, **then** nothing is
  added or removed.

## Tasks / Subtasks

- [x] Add `Core/Spec/SpecExporter` (model to spec, CRUD omitted) and `SpecWriter` (spec to YAML)
- [x] Add `spec export [path]` command
- [x] Core test: export then build gives an identical model; E2E covered by 1.6

## Dev Notes

- Design: `docs/plans/007-spec-file-apply.md`. Requirements: `planning-artifacts/prd.md`.
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

`spec export [path] [--force]` writes `architect.yaml` in the solution root by default. SpecExporter leaves out CRUD operations (they come back from the entity) and the Id that ModelEditor injects into bespoke update/delete commands; SpecWriter writes shorthand fields unless rules exist, block lists, quoting only when YAML needs it. Verified: exporting the applied billing sample and applying the export reports no model changes.

### File List

- `src/ArchitectLuna.Core/Spec/SpecExporter.cs`
- `src/ArchitectLuna.Core/Spec/SpecWriter.cs`
- `src/ArchitectLuna.Cli/Commands/SpecExportCommand.cs`
- `src/ArchitectLuna.Cli/Program.cs`
- `tests/ArchitectLuna.Core.Tests/Spec/SpecExportTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 1 |
| 2026-12-22 | Implemented, tests green, status done |
