# Story 2.6: Detailed user guide and cookbook (track B)

Status: done

## Story

As a person using the tool, I want a detailed guide with recipes, so that I understand how to work with it and around its limits.

## Acceptance Criteria

- **Given** `docs/`, **then** it holds a user guide (install, concepts, every command, the spec reference) and a cookbook of common tasks and workarounds, linked from the README.

## Tasks / Subtasks

- [x] Worked in the parallel track B thread ("ArchitectLuna Sprint 2: samples and docs"); tracked here

## Dev Notes

- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

### Completion Notes

- `docs/guide/`: index and concepts, getting started (macOS, Windows, Linux), the spec reference,
  workflows, cookbook, troubleshooting with the real messages, known limits, extending templates;
  linked from the README.
- The macOS and Windows install steps were written but not run on those systems (story 10.2).
- Merged in PR #18 (`54cd95f`).

### File List

- `docs/guide/*.md`, `README.md`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
| 2026-12-23 | Done: merged to master in PR #18 (`54cd95f`) on 2026-12-22; tracking brought up to date |
