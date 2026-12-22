# Story 1.3: `apply` builds a new solution from a spec

Status: done

## Story

As a developer, I want `architect-luna apply <spec>` to scaffold and generate a complete
solution, so that one command takes me from spec to building code.

## Acceptance Criteria

- **Given** a valid spec and no existing solution, **when** I run `apply`, **then** the solution
  is scaffolded with the spec's options next to the spec (or under `--output`), the model is
  saved, every file is generated, and it builds.
- **Given** a spec placed inside an existing solution root, **when** I run `apply`, **then** that
  root is used.
- **Given** an invalid spec, **when** I run `apply`, **then** it exits non-zero and writes nothing.
- **Given** a target folder that exists but isn't an ArchitectLuna solution, **when** I run
  `apply`, **then** it refuses with a clear message.

## Tasks / Subtasks

- [x] Add `ApplyCommand` (`apply <spec> [--output] [--no-format] [--allow-removals]`), register in `Program.cs`
- [x] Add `Cli/Scaffolding/SpecApplier` (resolve root, scaffold, save model, generate)
- [x] E2E test: apply a spec to a new folder and build it; invalid spec writes nothing

## Dev Notes

- Design: `docs/plans/007-spec-file-apply.md`. Requirements: `planning-artifacts/prd.md`.
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

`apply <spec> [-o dir] [--no-format] [--allow-removals]`. Root is the spec's folder when it already holds .architect/model.yaml, else <output or spec folder>/<solution>. All validation (spec, model, SDK) happens before anything is written; scaffolding runs without format and formatting runs once at the end. Proven by SpecApplyTests (both samples applied and built).

### File List

- `src/ArchitectLuna.Cli/Commands/ApplyCommand.cs`
- `src/ArchitectLuna.Cli/Scaffolding/SpecApplier.cs`
- `src/ArchitectLuna.Cli/Program.cs`
- `tests/ArchitectLuna.EndToEnd.Tests/SpecApplyTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 1 |
| 2026-12-22 | Implemented, tests green, status done |
