# Story 9.13: Fix the two plan-output tests

Status: done

## Story

As the maintainer, I want the fast suites green on master, so that a red test means something.

## Acceptance Criteria

See Story 9.13 in `../planning-artifacts/epics.md` (Epic 9) — kept there as the single source.

## Tasks / Subtasks

- [x] Make `RemovalMessageTests.Plan_AsksForTheFlag_OnlyWhenApplyWouldRefuse` read the printed plan without the shared console recording
- [x] Core, Mcp and Template suites all pass

## Dev Notes

- Checked 2026-12-23 on master `41a87f0`: Core 242/242, Mcp 26/26, Template 729/731; both failures are this test (`Substring(-1)`: the recording doesn't hold "1 to delete").
- Sprint 4, track C (`sprint-4.md`).
- Follow `AGENTS.md` invariants; size it per `docs/workflow/feature-workflow.md` before building.

## Dev Agent Record

### Agent Model Used

Claude Opus 5.5 (Sprint 4, track C thread)

### Completion Notes

With no terminal Spectre's width is -1 and `AnsiConsole.Record()` held nothing, so both cases failed even run alone. The plan's Files line is now `SpecReports.FilesLine`, which `PrintPlan` prints and the test checks directly. Core 242, Mcp 26, Template 731 on master `a24b247`; 283/26/742 after rebasing on track B.

### File List

- `src/ArchitectLuna.Cli/Output/SpecReports.cs`
- `tests/ArchitectLuna.Template.Tests/AiNative/RemovalMessageTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-23 | Story created |
| 2026-12-23 | Done (Sprint 4, track C) |
