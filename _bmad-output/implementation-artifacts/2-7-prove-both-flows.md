# Story 2.7: Prove both flows from a fresh clone (track A)

Status: ready-for-dev

## Story

As Martin, I want proof that a person and an agent can each go from nothing to a building solution, so that I can trust the AI-native setup.

## Acceptance Criteria

- **Given** a fresh clone, **when** I follow only `--help` (human flow), **then** I end with a solution that builds and whose tests pass.
- **Given** a fresh clone, **when** an agent takes a plain-language request through the skill (spec → validate → plan → apply → build → test), **then** the same holds; the summary is in the sprint record.

## Tasks / Subtasks

- [ ] Human flow from a fresh clone
- [ ] Agent flow from a fresh clone through the skill

## Dev Notes

- Design: `docs/plans/008-ai-native-cli.md`.
- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

### Completion Notes

### File List

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
