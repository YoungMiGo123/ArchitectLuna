# Story 2.4: Claude skill that turns a description into a solution (track A)

Status: done

## Story

As Martin, I want to describe an API in plain words and get a building solution, so that I don't have to write the spec myself.

## Acceptance Criteria

- **Given** a plain-language description, **when** the skill runs, **then** it writes a spec, runs `validate --json` until clean, shows the plan, applies, builds and tests, and reports the endpoints.
- It never passes `--allow-removals` without the user's say-so.
- It works from this repo (`dotnet run`) or with the installed tool.

## Tasks / Subtasks

- [x] `.claude/skills/architect-luna/SKILL.md` + spec cheat sheet reference
- [x] Try it end to end (Story 2.7)

## Dev Notes

- Design: `docs/plans/008-ai-native-cli.md`.
- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

`.claude/skills/architect-luna/SKILL.md` drives find CLI → understand → write spec → `validate --json` loop → `plan --json` → `apply --json` → build/test → report, with exit-code handling and a hard rule against `--allow-removals` without the person's yes. `references/spec-patterns.md` has worked examples (all validated by `AgentGuideTests`). Tightened after the 2.7 agent run: report bespoke stubs and what the tests cover, patterns for state-changing commands and "X's Ys" queries, a copyable `$AL` line.

### File List

- `.claude/skills/architect-luna/SKILL.md`, `references/spec-patterns.md`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
| 2026-12-22 | Implemented, tests green, status done |
