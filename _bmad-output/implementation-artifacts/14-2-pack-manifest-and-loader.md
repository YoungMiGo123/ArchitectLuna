# Story 14.2: Pack manifest and loader

Status: done

## Acceptance Criteria

See Story 14.2 in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Tasks / Subtasks

- [x] `pack.yaml` model and loader in Core, errors with field and file
- [x] Version ranges; public ids
- [x] Core tests

## Dev Notes

- Design: `docs/plans/019-packs-extensible-generation.md`; background `docs/plans/019-packs-background-design.md`
  (its stories 3.1–3.7 are the old numbers for 14.1–14.4 and 13.1).
- Sprint 5, track D (`sprint-5.md`). C# only; packs carry no executable code.
- Follow `AGENTS.md` invariants; a solution with no `packs:` is byte for byte unchanged.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

`pack.yaml` read key by key (did-you-mean), every error names file, line and field; versions and npm/NuGet-style ranges; content hash over LF-normalised files; files that could run refused; public ids checked at compose time with the list of public ids in the error.

### File List

src/ArchitectLuna.Core/Packs/{PackManifest,PackLoader,PackVersion,PackHash}.cs, tests/ArchitectLuna.Core.Tests/Packs/PackCoreTests.cs

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
| 2026-12-23 | Done (plan 020, packs foundation PR) |
