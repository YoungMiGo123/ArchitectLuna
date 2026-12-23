# Story 14.17: Packs from a URL

Status: done

## Acceptance Criteria

See Story 14.17 in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Tasks / Subtasks

- [x] https source for a zip or tar.gz with `pack.yaml` at its root
- [x] Download once into a cache outside the solution; offline once cached
- [x] Version and SHA-256 in the lock; optional `sha256:` in the spec; mismatch stops before writing
- [x] `packs pack <folder>` writes the archive and its checksum
- [x] Refuse archives with anything that would run; https only

## Dev Notes

- Martin, 2026-12-23: "We should have a way to handle their packs coming from local modules, or from a url. So that users can quickly prototype their own, import and build with it."
- Design: `docs/plans/019-packs-extensible-generation.md`. Sprint 5, track D (`sprint-5.md`), after 14.4.
- Follow `AGENTS.md` invariants; packs stay declarative.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

https sources (http only on loopback, for testing); zip or tar.gz with pack.yaml at the root or one top folder; cached under ~/.architect-luna/packs (ARCHITECT_LUNA_PACK_CACHE), used offline; spec sha256 or the lock's archive hash pins it, a mismatch stops before writing; `packs pack` writes a reproducible zip and .sha256; archives with traversal, links, execute bits or scripts refused. Proven with a locally served zip.

### File List

src/ArchitectLuna.Core/Packs/PackArchive.cs, src/ArchitectLuna.Cli/Packs/PackSources.cs, tests (PackArchiveTests, PackApplyTests)

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
| 2026-12-23 | Done (plan 020, packs foundation PR) |
