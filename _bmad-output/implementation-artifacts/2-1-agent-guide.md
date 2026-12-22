# Story 2.1: Agent guide (track A)

Status: done

## Story

As an AI agent (or a person new to the tool), I want one guide that explains how to use ArchitectLuna, so that I can write a correct spec and work in a generated solution without guessing.

## Acceptance Criteria

- **Given** the repo, **when** an agent opens `AGENTS.md`, **then** it starts with *Using ArchitectLuna* (what it does, spec format, validate → plan → apply, guardrails, verifying output) and then *Changing ArchitectLuna*; `CLAUDE.md` points to it.
- **Given** only the installed tool, **when** I run `architect-luna guide`, **then** the same usage guide is printed.
- **Given** a newly scaffolded solution, **then** it contains `AGENTS.md` and `CLAUDE.md` saying it is generated, where the spec is, what not to hand-edit and how to re-apply and verify.

## Tasks / Subtasks

- [x] Write the usage guide as an embedded resource in the CLI (`Guide/architect-luna-guide.md`) and add `guide`
- [x] Restructure root `AGENTS.md` (Using / Changing), update `CLAUDE.md`
- [x] Scaffold `AGENTS.md` + `CLAUDE.md` into new solutions; tests

## Dev Notes

- Design: `docs/plans/008-ai-native-cli.md`.
- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

Root `AGENTS.md` split into Part 1 (using the tool) and Part 2 (changing it); `CLAUDE.md` points to both. The usage guide is an embedded resource printed by `architect-luna guide` (workflow, JSON fields, exit and error codes, spec reference, what is generated versus hand-written, guardrails). New solutions get `AGENTS.md`/`CLAUDE.md` (written once). Tests: `AgentGuideTests` (every complete spec example in AGENTS.md, the guide and the skill validates against loader and schema; the guide names every option value, error code and exit code), E2E `AgentSurfaceTests` checks the scaffolded files. After the agent proof run (2.7), the guide and scaffolded AGENTS.md say plainly that bespoke handlers are stubs and generated tests are smoke tests.

### File List

- `AGENTS.md`, `CLAUDE.md`
- `src/ArchitectLuna.Cli/Guide/architect-luna-guide.md`, `Commands/GuideCommand.cs`, `ArchitectLuna.Cli.csproj`
- `src/ArchitectLuna.Cli/Scaffolding/AgentFiles.cs`, `SolutionScaffolder.cs`
- `tests/ArchitectLuna.Template.Tests/AiNative/AgentGuideTests.cs`, `tests/ArchitectLuna.EndToEnd.Tests/AgentSurfaceTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
| 2026-12-22 | Implemented, tests green, status done |
