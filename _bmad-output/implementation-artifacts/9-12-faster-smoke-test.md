# Story 9.12: Faster smoke test

Status: ready-for-dev

## Story

As a developer, I want the generated smoke test to finish in seconds, so that `dotnet test` stays quick with no database running.

## Acceptance Criteria

See Story 9.12 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [ ] Find what waits (the database readiness check) and skip or shorten it in the test host
- [ ] Template tests for the change; regenerate samples

## Dev Notes

- Plan 017, gap 12 (~60 s today).
- Sprint 4, track C (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
