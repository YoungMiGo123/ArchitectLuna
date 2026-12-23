# Story 14.4: Packs in the spec, a lock file and the local prototype loop

Status: done

## Acceptance Criteria

See Story 14.4 in `../planning-artifacts/epics.md` (Epic 14) — kept there as the single source.

## Tasks / Subtasks

- [x] `packs:` in the spec, schema and `spec export`
- [x] Local folder source (relative or absolute), read fresh on every `apply`: edit, re-apply, build, no publish step
- [x] `.architect/packs.lock` with content hash, built-in pack included; `plan`/`apply` say which pack changed and which files follow
- [x] `--locked` for CI: stop when a pack differs from the lock
- [x] `packs list` and `packs update`; MCP tools
- [x] No `packs:` means no change

## Dev Notes

- Design: `docs/plans/019-packs-extensible-generation.md`; background `docs/plans/019-packs-background-design.md`
  (its stories 3.1–3.7 are the old numbers for 14.1–14.4 and 13.1).
- Sprint 5, track D (`sprint-5.md`). C# only; packs carry no executable code.
- Follow `AGENTS.md` invariants; a solution with no `packs:` is byte for byte unchanged.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5

### Completion Notes

`packs:` in spec, schema, writer and `spec export`; `ArchitectModel.Packs` (omitted when empty); folders read fresh every run; `.architect/packs.lock` (built-in pack included); `plan`/`apply` report added/changed/removed packs with the files each shapes; `--locked`; `packs list`, `packs update`; MCP `list_packs`, `update_packs`. E2E: PackApplyEndToEndTests (both adapters build; edit, --locked refuses, apply shows the change).

### File List

src/ArchitectLuna.Cli/Packs/*, src/ArchitectLuna.Cli/Commands/PacksCommands.cs, src/ArchitectLuna.Core/Spec/*, src/ArchitectLuna.Core/Packs/PackLock.cs, src/ArchitectLuna.Mcp/*

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
| 2026-12-23 | Local prototype loop made explicit (Martin: prototype, import and build quickly) |
| 2026-12-23 | Done (plan 020, packs foundation PR) |
