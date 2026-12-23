# Story 2.5: Sample gallery covering every option (track B)

Status: done

## Story

As a person or agent learning the tool, I want many sample specs, so that every option and pattern has a working example to copy.

## Acceptance Criteria

- **Given** `samples/`, **then** the specs together use every spec option and value (adapters, persistence providers, architectures, API styles, frameworks, solution formats, apply modes, field forms, rules, bespoke commands and queries with routes), each with a header comment saying what it shows.
- Every sample validates and applies.

## Tasks / Subtasks

- [x] Worked in the parallel track B thread ("ArchitectLuna Sprint 2: samples and docs"); tracked here

## Dev Notes

- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

### Completion Notes

- Fourteen samples under `samples/<name>/`, each a spec (or a script of CLI commands) committed with the
  solution the tool generated from it; `samples/regenerate.sh` rebuilds them and `SampleGalleryTests`
  runs it with `--check --build`, so a generator change fails until the samples are regenerated.
- Together they use every option and value except `framework: net11.0` (needs the .NET 11 SDK); that
  one is covered since by `samples/auto-workshop` (story 9.9).
- Merged in PR #18 (`54cd95f`).

### File List

- `samples/*/` (README per sample), `samples/README.md`, `samples/regenerate.sh`
- `tests/ArchitectLuna.Template.Tests` (`SampleGalleryTests`, `SchemaAndSamplesTests`)

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
| 2026-12-23 | Done: merged to master in PR #18 (`54cd95f`) on 2026-12-22; tracking brought up to date |
