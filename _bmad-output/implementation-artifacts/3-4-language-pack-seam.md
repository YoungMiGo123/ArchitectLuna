# Story 3.4: Language-pack seam

Status: backlog

## Story

As a platform developer, I want one plug-in per language, so adding a language never touches Core or another language.

## Acceptance Criteria

See Story 3.4 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] `ILanguagePack` contract in Core (types, naming, comments, layout, adapters, providers, scaffolder)
- [ ] Move adapters/providers/scaffolding into `ArchitectLuna.Languages.CSharp`
- [ ] CLI resolves the pack from `language:`; cross-pack combinations rejected
- [ ] All existing Core/Template/E2E tests pass unchanged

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
