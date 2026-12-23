# Story 9.13: Fix the two plan-output tests

Status: ready-for-dev

## Story

As the maintainer, I want the fast suites green on master, so that a red test means something.

## Acceptance Criteria

See Story 9.13 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [ ] Make `RemovalMessageTests.Plan_AsksForTheFlag_OnlyWhenApplyWouldRefuse` read the printed plan without the shared console recording
- [ ] Core, Mcp and Template suites all pass

## Dev Notes

- Checked 2026-12-23 on master `41a87f0`: Core 242/242, Mcp 26/26, Template 729/731; both failures are this test (`Substring(-1)`: the recording doesn't hold "1 to delete").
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
