# Story 2.2: JSON Schema, validate and schema (track A)

Status: ready-for-dev

## Story

As a person or an agent writing a spec, I want a JSON Schema and a validate command, so that my editor autocompletes the spec and I find every mistake before anything is generated.

## Acceptance Criteria

- **Given** the repo, **then** `schema/architect-luna.spec.schema.json` exists and a test fails if it drifts from the definition the loader uses; `architect-luna schema [--output file]` prints or writes it.
- **Given** the sample specs, **then** they validate against the schema file, and the loader and schema agree on keys and option values.
- **Given** a spec with mistakes, **when** I run `architect-luna validate <spec>`, **then** every error has line, column, path, a stable code and a did-you-mean suggestion where one exists; nothing is written.
- **Given** `spec init` or `spec export`, **then** the spec starts with the editor hint and the schema file is written next to it; VS Code maps `samples/*.yaml` to the schema.

## Tasks / Subtasks

- [ ] One spec definition (keys + descriptions) shared by `SpecLoader` and `SpecSchema`
- [ ] Structured diagnostics (line, column, code, suggestion) on load and build
- [ ] `schema` and `validate` commands; committed schema file + drift test; samples validated with a JSON Schema validator in tests
- [ ] Editor hint in `spec init` / `spec export`; `.vscode/settings.json`

## Dev Notes

- Design: `docs/plans/008-ai-native-cli.md`.
- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
