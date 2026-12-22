# Story 3.9: Cross-language conformance suite

Status: backlog

## Story

As a platform developer, I want one test suite every pack must pass so languages cannot drift.

## Acceptance Criteria

See Story 3.9 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Golden route table per sample spec (verb + path), shared by all packs
- [ ] Envelope/status-code and health-probe checks against a running service
- [ ] Run for the C# pack on `samples/clinic` and `samples/commerce`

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
