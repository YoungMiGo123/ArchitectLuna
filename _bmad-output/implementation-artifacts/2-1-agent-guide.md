# Story 2.1: Agent guide (track A)

Status: ready-for-dev

## Story

As an AI agent (or a person new to the tool), I want one guide that explains how to use ArchitectLuna, so that I can write a correct spec and work in a generated solution without guessing.

## Acceptance Criteria

- **Given** the repo, **when** an agent opens `AGENTS.md`, **then** it starts with *Using ArchitectLuna* (what it does, spec format, validate → plan → apply, guardrails, verifying output) and then *Changing ArchitectLuna*; `CLAUDE.md` points to it.
- **Given** only the installed tool, **when** I run `architect-luna guide`, **then** the same usage guide is printed.
- **Given** a newly scaffolded solution, **then** it contains `AGENTS.md` and `CLAUDE.md` saying it is generated, where the spec is, what not to hand-edit and how to re-apply and verify.

## Tasks / Subtasks

- [ ] Write the usage guide as an embedded resource in the CLI (`Guide/architect-luna-guide.md`) and add `guide`
- [ ] Restructure root `AGENTS.md` (Using / Changing), update `CLAUDE.md`
- [ ] Scaffold `AGENTS.md` + `CLAUDE.md` into new solutions; tests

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
