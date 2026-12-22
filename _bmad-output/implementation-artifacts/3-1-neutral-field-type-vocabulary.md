# Story 3.1: Neutral field-type vocabulary

Status: backlog

## Story

As a platform developer, I want spec and model use language-neutral field types (`uuid`, `int64`, `datetime`, ...) with C# names accepted as aliases, so one spec can be generated in any language.

## Acceptance Criteria

See Story 3.1 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Define the neutral type list and C# alias table (Core)
- [ ] SpecLoader/ModelEditor store neutral types; unknown types are errors with line numbers
- [ ] CrudSynthesizer `Id` becomes `uuid`
- [ ] C# pack maps neutral → C# types; generated output byte-identical (snapshot tests)
- [ ] Model schemaVersion bump + upgrade of stored C# names

## Dev Notes

- Requirements: `../planning-artifacts/prd.md`, Initiative 3 (FR19–FR24, NFR6–NFR7).
- Classify per `docs/workflow/feature-workflow.md`; anything touching `Core/Model` or
  `Core/Generation` is L and needs a plan in `docs/plans/` first.
- Invariant to protect throughout: the C# pack's generated output stays identical (snapshot +
  E2E suites green) unless the story says otherwise.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created (backlog) — multi-language readiness, implementation scheduled separately |
