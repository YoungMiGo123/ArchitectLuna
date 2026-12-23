# Story 12.3: Concurrency and timeouts

Status: ready-for-dev

## Acceptance Criteria

See Story 12.3 in `../planning-artifacts/epics.md` (Epic 12) — kept there as the single source.

## Tasks / Subtasks

- [ ] `concurrency: true` row version; stale update answers 409
- [ ] Request timeouts; graceful shutdown

## Dev Notes

- Design and direction: `docs/plans/018-csharp-production-ready.md`.
- Sprint 5, track B (`sprint-5.md`).
- Follow `AGENTS.md` invariants; an existing solution that doesn't set a new key is unchanged by `apply` unless the PR says so.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
