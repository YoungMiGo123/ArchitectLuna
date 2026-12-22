# Story 3.10: Second-language spike (TypeScript)

Status: backlog

## Story

As a platform developer, I want one non-C# pack generating a real service, proving the seam before Java and Python.

## Acceptance Criteria

See Story 3.10 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Plan doc choosing the TypeScript framework (NestJS or Fastify) and persistence
- [ ] Generate `samples/clinic` with `language: typescript`; build; pass conformance suite
- [ ] Record seam gaps as new stories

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
