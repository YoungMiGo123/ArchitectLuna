# Story 3.7: Pack-owned handler bodies and persistence

Status: backlog

## Story

As a platform developer, I want persistence providers belong to a language pack so handler bodies never cross languages.

## Acceptance Criteria

See Story 3.7 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Scope `IPersistenceGenerator` registration to a pack
- [ ] Re-express plan 011's `MessagingIntegration` as a C#-pack integration
- [ ] Docs: HandlerBinding is pack-language source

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
