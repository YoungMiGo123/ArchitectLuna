# Story 9.10: Rename an entity and keep its table

Status: ready-for-dev

## Story

As a developer, I want to rename an entity without losing its rows, so that a better name doesn't cost data.

## Acceptance Criteria

See Story 9.10 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [ ] `renamedFrom` on entities (loader, schema, writer, diff with `renamed`)
- [ ] EF Core: rewrite drop and create into `RenameTable` in Up and Down
- [ ] Links follow the new name
- [ ] Marten behaviour documented

## Dev Notes

- Plan 017, gap 13. Builds on 9.5 (`renamedFrom` on fields, `EfMigrations.RenameColumns`).
- Sprint 4, track B (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
