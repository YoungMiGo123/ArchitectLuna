# Story 3.2: Neutral validation-rule vocabulary

Status: backlog

## Story

As a platform developer, I want validation rules are structured and language-neutral, rendered by each language's validation library.

## Acceptance Criteria

See Story 3.2 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Structured rule model + spec syntax (`minLength: 3`, `range: [5, 240]`, ...)
- [ ] Map known FluentValidation strings; pass unknown ones through as C#-only with a warning
- [ ] DefaultValidationRules emits neutral rules
- [ ] C# pack renders FluentValidation exactly as today

## Dev Notes

- Requirements: `../planning-artifacts/prd.md`, Initiative 3 (FR10–FR15, NFR4–NFR5).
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
