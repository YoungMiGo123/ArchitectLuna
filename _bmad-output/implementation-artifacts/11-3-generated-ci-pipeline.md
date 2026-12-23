# Story 11.3: A generated CI pipeline

Status: ready-for-dev

## Acceptance Criteria

See Story 11.3 in `../planning-artifacts/epics.md` (Epic 11) — kept there as the single source.

## Tasks / Subtasks

- [ ] `ci:` spec key (github-actions default, azure-devops, none)
- [ ] Build, fast and integration tests, container image tagged with the commit
- [ ] Edits to the pipeline survive `apply`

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
