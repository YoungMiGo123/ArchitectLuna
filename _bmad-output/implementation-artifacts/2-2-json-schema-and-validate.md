# Story 2.2: JSON Schema, validate and schema (track A)

Status: done

## Story

As a person or an agent writing a spec, I want a JSON Schema and a validate command, so that my editor autocompletes the spec and I find every mistake before anything is generated.

## Acceptance Criteria

- **Given** the repo, **then** `schema/architect-luna.spec.schema.json` exists and a test fails if it drifts from the definition the loader uses; `architect-luna schema [--output file]` prints or writes it.
- **Given** the sample specs, **then** they validate against the schema file, and the loader and schema agree on keys and option values.
- **Given** a spec with mistakes, **when** I run `architect-luna validate <spec>`, **then** every error has line, column, path, a stable code and a did-you-mean suggestion where one exists; nothing is written.
- **Given** `spec init` or `spec export`, **then** the spec starts with the editor hint and the schema file is written next to it; VS Code maps `samples/*.yaml` to the schema.

## Tasks / Subtasks

- [x] One spec definition (keys + descriptions) shared by `SpecLoader` and `SpecSchema`
- [x] Structured diagnostics (line, column, code, suggestion) on load and build
- [x] `schema` and `validate` commands; committed schema file + drift test; samples validated with a JSON Schema validator in tests
- [x] Editor hint in `spec init` / `spec export`; `.vscode/settings.json`

## Dev Notes

- Design: `docs/plans/008-ai-native-cli.md`.
- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

`SpecDefinition` is the one list of keys and descriptions; `SpecLoader` takes allowed keys from it and `SpecSchema` builds the draft 2020-12 schema from it plus `SpecVocabulary`. Loader errors are `SpecDiagnostic`s (code, path, line, column, did-you-mean); `Errors` strings kept. `validate` checks file and model without writing; `schema [--output]`; `spec init`/`spec export` write the editor hint and the schema beside the spec; `.vscode/settings.json` maps `samples/*.yaml`. The loader stays a node walker (better messages, shorthand forms); the schema is generated, and tests guard the agreement: committed schema equals the generated one, every `samples/*.yaml` passes both loader and schema (JsonSchema.Net, test-only), seven invalid specs fail both.

### File List

- `src/ArchitectLuna.Core/Spec/SpecDefinition.cs`, `SpecDiagnostic.cs`, `SpecSchema.cs`, `SpecLoader.cs`, `EndpointList.cs`
- `schema/architect-luna.spec.schema.json`, `.vscode/settings.json`, `.gitignore`
- `src/ArchitectLuna.Cli/Commands/ValidateCommand.cs`, `SchemaCommand.cs`, `SpecInitCommand.cs`, `SpecExportCommand.cs`
- `tests/ArchitectLuna.Core.Tests/Spec/SpecDiagnosticsTests.cs`, `tests/ArchitectLuna.Template.Tests/AiNative/SchemaAndSamplesTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
| 2026-12-22 | Implemented, tests green, status done |
