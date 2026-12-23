# Story 14.1: Golden output corpus

Status: ready-for-dev

## Acceptance Criteria

See Story 14.1 in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Tasks / Subtasks

- [ ] In-memory render of every option combination, no `dotnet` calls
- [ ] Hash file per combination in `tests/golden/`, update script
- [ ] Fast-suite test that names combination, file and first differing line

## Dev Notes

- Design: `docs/plans/019-packs-extensible-generation.md`; background `docs/plans/019-packs-background-design.md`
  (its stories 3.1–3.7 are the old numbers for 14.1–14.4 and 13.1).
- Sprint 5, track D (`sprint-5.md`). C# only; packs carry no executable code.
- Follow `AGENTS.md` invariants; a solution with no `packs:` is byte for byte unchanged.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
