# Story 1.1: Spec file format and loader

Status: ready-for-dev

## Story

As a developer, I want a readable YAML spec format with clear error messages, so that I can
describe a solution in one file and find mistakes before anything is generated.

## Acceptance Criteria

- **Given** a spec with solution options, features, entities, fields (shorthand and long form),
  rules, bespoke commands and queries, **when** it is loaded, **then** every value is read into a
  `SolutionSpec` with defaults filled for omitted options.
- **Given** a spec with unknown keys, wrong value types, unknown option values or missing
  required names, **when** it is loaded, **then** all errors are returned together, each naming
  the line and the path of the entry.
- **Given** a spec that is not valid YAML, **when** it is loaded, **then** one error names the line.

## Tasks / Subtasks

- [ ] Add `Core/Spec/SolutionSpec.cs` (spec records) and `SpecLoader` (YamlDotNet node walk with line-aware errors)
- [ ] Field shorthand (`Name: Type`, `"Name:Type"`) and long form (`name`/`type`/`rules`)
- [ ] Defaults for omitted options; allowed-value checks
- [ ] Core tests: `Spec/SpecLoaderTests`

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
