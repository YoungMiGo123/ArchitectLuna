# Story 3.5: Language-neutral generation context

Status: backlog

## Story

As a platform developer, I want generation targets are logical layers + module scoping that each pack maps to its own folders and package identifiers.

## Acceptance Criteria

See Story 3.5 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Rename/reshape `GenerationContext`/`ProjectTarget` around logical layers
- [ ] Pack supplies the physical layout and identifier style
- [ ] C# paths/namespaces unchanged (incl. `Features/{Module}/{Feature}/`)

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
