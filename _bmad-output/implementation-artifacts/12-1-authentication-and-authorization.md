# Story 12.1: Authentication and authorization

Status: ready-for-dev

## Acceptance Criteria

See Story 12.1 in `../planning-artifacts/epics.md` (Epic 12) — kept there as the single source.

## Tasks / Subtasks

- [ ] Plan in `docs/plans/` first (L)
- [ ] `auth:` spec key (JWT / OpenID Connect), `public: true`, `policy:`
- [ ] Policies in a protected region
- [ ] Test tokens in generated tests; 401 without one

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
