# Story 3.8: Neutral operational contract

Status: backlog

## Story

As a platform developer, I want every generated service exposes the same health probes, container and Kubernetes shape in any language.

## Acceptance Criteria

See Story 3.8 in `../planning-artifacts/epics.md` (Epic 3) — kept there as the single source.

## Tasks / Subtasks

- [ ] Specify the contract once (probes, non-root image, Deployment/Service, probe wiring)
- [ ] Pack scaffolders implement it; C# pack already does (plan 008)
- [ ] Conformance checks in Story 3.9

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
