# Story 11.1: Integration tests on a real database

Status: ready-for-dev

## Acceptance Criteria

See Story 11.1 in `../planning-artifacts/epics.md` (Epic 11) — kept there as the single source.

## Tasks / Subtasks

- [ ] Testcontainers for PostgreSQL, SQL Server and Marten in the generated test project
- [ ] Apply migrations, call every generated endpoint (CRUD, links, unique 409)
- [ ] Skip with a message when no container runtime
- [ ] Regenerate samples

## Dev Notes

- Design and direction: `docs/plans/018-csharp-production-ready.md`.
- Sprint 5, track A (`sprint-5.md`).
- Follow `AGENTS.md` invariants; an existing solution that doesn't set a new key is unchanged by `apply` unless the PR says so.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created for Sprint 5 |
