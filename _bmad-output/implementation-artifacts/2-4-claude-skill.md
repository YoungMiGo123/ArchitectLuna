# Story 2.4: Claude skill that turns a description into a solution (track A)

Status: ready-for-dev

## Story

As Martin, I want to describe an API in plain words and get a building solution, so that I don't have to write the spec myself.

## Acceptance Criteria

- **Given** a plain-language description, **when** the skill runs, **then** it writes a spec, runs `validate --json` until clean, shows the plan, applies, builds and tests, and reports the endpoints.
- It never passes `--allow-removals` without the user's say-so.
- It works from this repo (`dotnet run`) or with the installed tool.

## Tasks / Subtasks

- [ ] `.claude/skills/architect-luna/SKILL.md` + spec cheat sheet reference
- [ ] Try it end to end (Story 2.7)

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
