# Story 1.4: Re-apply a changed spec safely

Status: done

## Story

As a developer, I want to edit the spec and re-run `apply`, so that my solution follows the spec
without losing hand-written code.

## Acceptance Criteria

- **Given** an applied spec, **when** I add a feature, entity, field, rule, command or query and
  re-apply, **then** the new code is generated, hand-edited regions are kept, and the run prints
  what was added.
- **Given** a spec whose scaffold settings differ from the solution, **when** I re-apply,
  **then** it refuses, naming each setting, its current value and the spec's value.
- **Given** a spec that removes elements, **when** I re-apply without `--allow-removals`,
  **then** it refuses and lists what would be removed; **with** `--allow-removals`, generated
  files no longer produced are deleted, hand-edited ones are first copied to
  `.architect/removed/`, the manifest is cleaned up, and the solution builds.
- **Given** an unchanged spec, **when** I re-apply, **then** no generated file changes.

## Tasks / Subtasks

- [x] Add `Core/Spec/SpecDiff` (added/removed elements, scaffold-setting conflicts)
- [x] Read framework from `Directory.Build.props` and solution format from the solution file for the conflict check
- [x] Add `ProtectedRegionMerger.EditedRegions` and `Core/Manifest/ManifestPruner` (delete stale files, back up hand-edited ones, clean manifest)
- [x] `GenerationRunner` returns the files it wrote and can prune
- [x] Core tests for diff and pruner; E2E re-apply test with a hand-edited handler and a removal

## Dev Notes

- Design: `docs/plans/007-spec-file-apply.md`. Requirements: `planning-artifacts/prd.md`.
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

Re-apply checks scaffold-fixed settings (solution, adapter, persistence, architecture, apiStyle, framework from Directory.Build.props, solution format from the solution file), lists added/changed/removed via SpecDiff, and refuses removals without --allow-removals. With it, ManifestPruner deletes generated files no longer produced and backs up ones with edited regions (ProtectedRegionMerger.EditedRegions) to .architect/removed/. An unchanged spec leaves every generated .cs file byte-identical (E2E hash check).

### File List

- `src/ArchitectLuna.Core/Spec/SpecDiff.cs`
- `src/ArchitectLuna.Core/Manifest/ManifestPruner.cs`
- `src/ArchitectLuna.Core/ProtectedRegions/ProtectedRegionMerger.cs`
- `src/ArchitectLuna.Cli/Scaffolding/GenerationRunner.cs`
- `tests/ArchitectLuna.Core.Tests/Spec/SpecDiffTests.cs`
- `tests/ArchitectLuna.Core.Tests/Manifest/ManifestPrunerTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 1 |
| 2026-12-22 | Implemented, tests green, status done |
