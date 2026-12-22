# Story 2.7: Prove both flows from a fresh clone (track A)

Status: done

## Story

As Martin, I want proof that a person and an agent can each go from nothing to a building solution, so that I can trust the AI-native setup.

## Acceptance Criteria

- **Given** a fresh clone, **when** I follow only `--help` (human flow), **then** I end with a solution that builds and whose tests pass.
- **Given** a fresh clone, **when** an agent takes a plain-language request through the skill (spec → validate → plan → apply → build → test), **then** the same holds; the summary is in the sprint record.

## Tasks / Subtasks

- [x] Human flow from a fresh clone
- [x] Agent flow from a fresh clone through the skill

## Dev Notes

- Design: `docs/plans/008-ai-native-cli.md`.
- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

Both flows run from fresh clones of `claude/project-thread-rykz5w` (commit 165af9b), recorded in `sprint-2.md`. Human: `--help` → `spec init` → a typo caught by `validate` (file:line:column) → `plan` → `apply` → build 0 warnings/0 errors, 3 test projects pass → add a field, `plan`, re-apply, build and tests green. Agent: a fresh Claude subagent given only the skill and a plain-language physio-clinic request wrote a valid spec first time, validated, planned, applied, built and tested green (17 endpoints). Its feedback led to `handlersToWrite` in the JSON and human output and to clearer docs about stubs, query results, relationships and test coverage.

### File List

- `_bmad-output/implementation-artifacts/sprint-2.md`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
| 2026-12-22 | Implemented, tests green, status done |
