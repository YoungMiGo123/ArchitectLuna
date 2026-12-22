# Story 3.3: `language:` setting and pack-owned vocabularies

Status: backlog

## Story

As a platform developer, I want the spec names its language and the pack owns valid adapters, persistence providers and API styles, so Core stops naming .NET frameworks.

## Acceptance Criteria

See Story 3.3 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] `language:` key (default `csharp`) in spec and model
- [ ] Replace `ApiStyle`/`PersistenceProvider` enums and ModelValidator adapter list with pack-validated strings
- [ ] schemaVersion upgrade for existing model.yaml files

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
