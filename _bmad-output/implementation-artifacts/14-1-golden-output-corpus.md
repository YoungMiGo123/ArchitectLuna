# Story 14.1: Golden output corpus

Status: done

## Acceptance Criteria

See Story 14.1 in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Tasks / Subtasks

- [x] In-memory render of every option combination, no `dotnet` calls
- [x] Hash file per combination in `tests/golden/`, update script
- [x] Fast-suite test that names combination, file and first differing line

## Dev Notes

- Design: `docs/plans/019-packs-extensible-generation.md`; background `docs/plans/019-packs-background-design.md`
  (its stories 3.1–3.7 are the old numbers for 14.1–14.4 and 13.1).
- Sprint 5, track D (`sprint-5.md`). C# only; packs carry no executable code.
- Follow `AGENTS.md` invariants; a solution with no `packs:` is byte for byte unchanged.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

tests/golden/<spec>.txt (hash per file per combination) + <spec>.blobs.gz (each distinct content once) for auto-workshop, custom-operations, fields-and-rules × 2 adapters × 5 persistence × 2 architectures × 2 API styles; failures name the combination, file and first differing line; tests/golden/update.sh accepts a change. Covers Produce plus the in-memory scaffold files; project and solution files come with 14.9.

### File List

tests/ArchitectLuna.Template.Tests/Golden/*, tests/golden/*

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
| 2026-12-23 | Done (plan 020, packs foundation PR) |
