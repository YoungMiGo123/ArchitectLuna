# Story 3.6: Comment-syntax-aware protected regions

Status: backlog

## Story

As a platform developer, I want hand-written regions survive regeneration in every language.

## Acceptance Criteria

See Story 3.6 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Region markers built from the pack's comment syntax
- [ ] ProtectedRegionMerger parses any configured syntax
- [ ] Regression tests for `//` and `#`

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
