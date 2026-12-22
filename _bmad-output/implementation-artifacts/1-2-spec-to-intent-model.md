# Story 1.2: Spec turned into the Intent Model

Status: ready-for-dev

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

- [ ] Add `Core/Spec/SpecModelBuilder` using `ModelEditor` for every element
- [ ] Let `ModelEditor.AddCommand`/`AddQuery` take an optional route
- [ ] Run `ModelValidator` on the result
- [ ] Core tests: `Spec/SpecModelBuilderTests` (CRUD parity with `add entity`, determinism, errors)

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
