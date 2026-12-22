# Story 1.5: Export a spec from an existing project

Status: ready-for-dev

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

- [ ] Add `Core/Spec/SpecExporter` (model to spec, CRUD omitted) and `SpecWriter` (spec to YAML)
- [ ] Add `spec export [path]` command
- [ ] Core test: export then build gives an identical model; E2E covered by 1.6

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
