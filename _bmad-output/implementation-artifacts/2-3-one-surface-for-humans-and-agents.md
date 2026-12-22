# Story 2.3: One surface for humans and agents (track A)

Status: done

## Story

As an agent driving the CLI, I want structured output and predictable exit codes, and as a person, I want readable output and helpful `--help`, from the same commands.

## Acceptance Criteria

- **Given** `--json` on `validate`, `plan` or `apply`, **then** exactly one JSON document is printed on stdout and progress goes to stderr.
- **Given** `plan <spec>` or `apply --dry-run`, **then** I see what `apply` would do and nothing is written.
- Exit codes 0 ok, 1 invalid spec, 2 refused for safety, 3 failed while running, 64 bad command line, documented in `--help`, the guide and `AGENTS.md`.
- Every command has a description and examples in `--help`; `spec init` creates a commented starter spec; nothing prompts when input or output is redirected.

## Tasks / Subtasks

- [x] `CliResult` JSON envelope + exit codes; stdout/stderr split in JSON mode
- [x] `plan` command and `apply --dry-run` (model diff, refusals, endpoints, files)
- [x] `--json` on validate/plan/apply; exception handler maps bad command lines to 64
- [x] Descriptions + examples on every command; `spec init`

## Dev Notes

- Design: `docs/plans/008-ai-native-cli.md`.
- Epic 2 in `../planning-artifacts/epics.md`; requirements in `../planning-artifacts/prd.md` (addendum).
- Follow `AGENTS.md` invariants; Core stays framework-free and the CLI stays a thin shell.

## Dev Agent Record

### Agent Model Used

Claude (Claude Code)

### Completion Notes

`SpecApplier.Assess` decides everything before writing and returns a result; `apply`, `plan` and `--json` share it. `plan`/`apply --dry-run` show action, changes, endpoints, files to create/delete (hand-edited flagged), kept and stale regions, and `handlersToWrite`; they exit with apply's code. `GenerationRunner.Produce` renders in memory. `--json` swaps Spectre's console to stderr so stdout is one JSON document. Exit codes 0/1/2/3/64 (exception handler maps Spectre's -1). Descriptions and examples on every command. Existing prompts already skip when input/output is redirected. Verified by E2E `AgentSurfaceTests` (exit codes, JSON shape, plan writes nothing, removal and fixed-setting refusals) and the unchanged `SpecApplyTests`.

### File List

- `src/ArchitectLuna.Cli/Output/CliOutput.cs`, `SpecReports.cs`
- `src/ArchitectLuna.Cli/Commands/ApplyCommand.cs`, `PlanCommand.cs`, `Program.cs`
- `src/ArchitectLuna.Cli/Scaffolding/SpecApplier.cs`, `SpecPlanner.cs`, `GenerationRunner.cs`
- `tests/ArchitectLuna.EndToEnd.Tests/AgentSurfaceTests.cs`

## Change Log

| Date | Change |
|---|---|
| 2026-12-22 | Story created for Sprint 2 |
| 2026-12-22 | Implemented, tests green, status done |
