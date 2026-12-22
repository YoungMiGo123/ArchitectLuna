# Story 1.2: Spec turned into the Intent Model

Status: done

## Story

As a developer, I want the spec turned into the same model the `add` commands build, so that a
spec-built solution is identical to one built by hand.

## Acceptance Criteria

- **Given** a loaded spec, **when** it is converted, **then** features, entities (with full CRUD
  synthesized), fields, rules, bespoke commands (with kind and route) and queries (with params
  and route) are added through `ModelEditor`, in spec order.
- **Given** duplicate names or route clashes in the spec, **when** it is converted and validated,
  **then** the `ModelEditor`/`ModelValidator` errors are returned and nothing is written.
- **Given** the same spec twice, **when** converted, **then** the two models serialize to
  identical YAML.

## Tasks / Subtasks

- [x] Add `Core/Spec/SpecModelBuilder` using `ModelEditor` for every element
- [x] Let `ModelEditor.AddCommand`/`AddQuery` take an optional route
- [x] Run `ModelValidator` on the result
- [x] Core tests: `Spec/SpecModelBuilderTests` (CRUD parity with `add entity`, determinism, errors)

## Dev Notes

- Design: `docs/plans/007-spec-file-apply.md`. Requirements: `planning-artifacts/prd.md`.
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

The spec is replayed onto an empty model through ModelEditor (AddFeature, AddEntity, AddCommand, AddQuery), so CRUD synthesis and duplicate rules are the add commands' own. ModelEditor.AddCommand/AddQuery gained an optional route. A test proves a spec-built model serializes identically to one built with ModelEditor by hand, and that building twice is identical.

### File List

- `src/ArchitectLuna.Core/Spec/SpecModelBuilder.cs`
- `src/ArchitectLuna.Core/Editing/ModelEditor.cs`
- `tests/ArchitectLuna.Core.Tests/Spec/SpecModelBuilderTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 1 |
| 2026-12-22 | Implemented, tests green, status done |
