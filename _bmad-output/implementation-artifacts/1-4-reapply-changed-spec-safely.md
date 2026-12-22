# Story 1.4: Re-apply a changed spec safely

Status: ready-for-dev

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

- [ ] Add `Core/Spec/SpecDiff` (added/removed elements, scaffold-setting conflicts)
- [ ] Read framework from `Directory.Build.props` and solution format from the solution file for the conflict check
- [ ] Add `ProtectedRegionMerger.EditedRegions` and `Core/Manifest/ManifestPruner` (delete stale files, back up hand-edited ones, clean manifest)
- [ ] `GenerationRunner` returns the files it wrote and can prune
- [ ] Core tests for diff and pruner; E2E re-apply test with a hand-edited handler and a removal

## Dev Notes

- Design: `docs/plans/007-spec-file-apply.md`. Requirements: `planning-artifacts/prd.md`.
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 1 |
