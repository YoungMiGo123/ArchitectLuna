# Story 14.17: Packs from a URL

Status: ready-for-dev

## Acceptance Criteria

See Story 14.17 in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Tasks / Subtasks

- [ ] https source for a zip or tar.gz with `pack.yaml` at its root
- [ ] Download once into a cache outside the solution; offline once cached
- [ ] Version and SHA-256 in the lock; optional `sha256:` in the spec; mismatch stops before writing
- [ ] `packs pack <folder>` writes the archive and its checksum
- [ ] Refuse archives with anything that would run; https only

## Dev Notes

- Martin, 2026-12-23: "We should have a way to handle their packs coming from local modules, or from a url. So that users can quickly prototype their own, import and build with it."
- Design: `docs/plans/019-packs-extensible-generation.md`. Sprint 5, track D (`sprint-5.md`), after 14.4.
- Follow `AGENTS.md` invariants; packs stay declarative.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
