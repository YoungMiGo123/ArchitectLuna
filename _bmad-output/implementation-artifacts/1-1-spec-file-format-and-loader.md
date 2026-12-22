# Story 1.1: Spec file format and loader

Status: done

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

- [x] Add `Core/Spec/SolutionSpec.cs` (spec records) and `SpecLoader` (YamlDotNet node walk with line-aware errors)
- [x] Field shorthand (`Name: Type`, `"Name:Type"`) and long form (`name`/`type`/`rules`)
- [x] Defaults for omitted options; allowed-value checks
- [x] Core tests: `Spec/SpecLoaderTests`

## Dev Notes

- Design: `docs/plans/007-spec-file-apply.md`. Requirements: `planning-artifacts/prd.md`.
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

Spec is read by walking YamlDotNet nodes so fields accept three forms (`Name: Type`, `"Name:Type"`, long form with rules), unknown keys are errors, and every error carries its path and line. Option values stay kebab-case strings; the CLI supplies adapter, persistence, framework and solution-format vocabularies so Core names no frameworks. Note: a rule containing a comma must be quoted inside a flow list (`["InclusiveBetween(1, 10)"]`) or written as a block list.

### File List

- `src/ArchitectLuna.Core/Spec/SolutionSpec.cs`
- `src/ArchitectLuna.Core/Spec/SpecVocabulary.cs`
- `src/ArchitectLuna.Core/Spec/SpecLoader.cs`
- `tests/ArchitectLuna.Core.Tests/Spec/SpecLoaderTests.cs`
- `tests/ArchitectLuna.Core.Tests/Spec/SpecTestData.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 1 |
| 2026-12-22 | Implemented, tests green, status done |
