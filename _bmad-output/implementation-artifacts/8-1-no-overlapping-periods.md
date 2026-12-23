# Story 8.1: No overlapping periods (`noOverlap`)

Status: ready-for-dev

## Story

As a developer, I want to say in the spec that two bookings of the same machine can't overlap, so that double bookings are impossible without writing database code.

## Acceptance Criteria

See Story 8.1 in `../planning-artifacts/epics.md` (Epic 8) — kept there as the single source.

## Tasks / Subtasks

- [ ] Plan: the guarantee per provider, and the default for the end date
- [ ] Spec key end to end (loader, schema, export, diff, guide, MCP, sample)
- [ ] Constraint or lock per provider
- [ ] Test with simultaneous requests

## Dev Notes

- Requirements: `../planning-artifacts/prd.md`, Initiative 7 (FR44).
- Until then, the by-hand way for PostgreSQL is in `docs/guide/cookbook.md`.
- L per `docs/workflow/feature-workflow.md`: needs a plan in `docs/plans/` first.
- Sprint 4, track A (`sprint-4.md`): the same thread as 9.3, both change list and write paths per provider.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created (backlog) |
| 2026-12-23 | Proposed for Sprint 4, track A (ready-for-dev) |
