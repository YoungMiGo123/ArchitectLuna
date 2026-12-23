# Story 9.11: Column size from maximum length

Status: ready-for-dev

## Story

As a developer, I want `MaximumLength(n)` to size the column, so that the database enforces what the validator checks.

## Acceptance Criteria

See Story 9.11 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [ ] EF Core `HasMaxLength(n)` from the rule, both providers
- [ ] Warning when an existing field gets shorter
- [ ] Regenerate samples

## Dev Notes

- Plan 017, gap 14. Changes the migration for every existing solution with `MaximumLength`: call it out in the PR.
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
