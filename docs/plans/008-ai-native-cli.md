# Plan 008: AI-native CLI (one surface for humans and agents)

- **Status:** Done (track A)
- **Complexity:** L (new CLI verbs: `validate`, `plan`, `schema`, `guide`, `spec init`; changes to
  scaffolded output: `AGENTS.md`/`CLAUDE.md` in every new solution)
- **Author:** Claude (Claude Code), Sprint 2 track A
- **Date started:** 2026-12-22
- **Checklist used:** `docs/workflow/checklists/new-cli-command.md`
- **Stories:** 2.1, 2.2, 2.3, 2.4, 2.7 (`_bmad-output/planning-artifacts/epics.md`, Epic 2)

## Summary

After Sprint 1 a spec file builds a whole solution, but only a reader of the README can write
one confidently, and the CLI speaks only to people. This plan makes the same tool equally usable
by a person and an AI agent: a usage guide shipped in the tool (`guide`) and in `AGENTS.md`; a
JSON Schema generated from the definition the loader uses (`schema`), which editors use for
autocomplete; `validate` and `plan` (dry run) commands; `--json` output with stable error codes
and exit codes on `validate`/`plan`/`apply`; `--help` with examples everywhere; `spec init` for a
starter spec; every scaffolded solution carrying its own `AGENTS.md`/`CLAUDE.md`; and a Claude
skill that turns a plain-language description into a validated, applied, built solution.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core` | `Spec/SpecDefinition` (keys + descriptions, single source for loader and schema); `Spec/SpecSchema` (JSON Schema builder, System.Text.Json only); `Spec/SpecDiagnostic` (line, column, path, code, message, suggestion); loader reports diagnostics with codes and did-you-mean; `Spec/SpecPlan` (endpoints + file plan, pure). |
| `ArchitectLuna.Templates` (`.sbn` files) | Unaffected. |
| `ArchitectLuna.Adapters.Mediator` / `.Wolverine` | Unaffected (plan reuses `RouteInference`, the shared route source). |
| `ArchitectLuna.Persistence.*` | Unaffected. |
| `ArchitectLuna.Cli` | New commands `validate`, `plan`, `schema`, `guide`, `spec init`; `apply --json/--dry-run`; `CliOutput` (JSON envelope, stdout/stderr split, exit codes); exception handler → exit 64; descriptions/examples on every command; `GenerationRunner.Produce` split out of `Run` so `plan` can render files in memory; scaffolder writes `AGENTS.md`/`CLAUDE.md`; embedded `Guide/architect-luna-guide.md`. |
| `ArchitectLuna.Ui` | Unaffected (gap recorded: no schema-driven editing in the UI). |
| Tests | Core: schema drift vs committed file, samples validate against the schema (JsonSchema.Net, test-only), loader diagnostics/codes/suggestions, plan. E2E: `validate`/`plan`/`apply --json` through the real CLI, exit codes, scaffolded `AGENTS.md`. |
| Docs / repo | `AGENTS.md` (Using / Changing), `CLAUDE.md`, `schema/architect-luna.spec.schema.json`, `.vscode/settings.json`, `.claude/skills/architect-luna/`, README pointer, ROADMAP. Detailed human docs and samples are track B's (stories 2.5, 2.6). |

## Design decisions

1. **The loader stays a hand-written node walker; the schema is generated from the same
   definition.** A JSON Schema validator can't produce the loader's errors (shorthand field
   forms, line-numbered paths, retired-value messages) and would add a runtime dependency. Instead
   `SpecDefinition` holds every key with its description, `SpecLoader` takes its allowed keys from
   it and `SpecSchema` builds the schema from it plus `SpecVocabulary`. A test fails when the
   committed schema file differs from the generated one, and the samples are validated against
   the committed file with a real JSON Schema validator in tests. Rejected: validating with a
   JSON Schema library at runtime (worse messages, second source of rules).
2. **Field types in the schema are open.** Any C# type is accepted (the generator passes it
   through), so the schema offers the common types for autocomplete (`anyOf` an enum and a
   pattern) without rejecting others.
3. **Diagnostics are structured; strings stay for compatibility.** `SpecLoadResult.Errors`
   (strings) is kept and now derives from `Diagnostics` (path, line, column, code, message,
   suggestion), so existing callers and tests keep working.
4. **One output switch, not a separate agent mode.** Every command prints the same readable text
   by default. `--json` writes exactly one JSON document to stdout and routes everything else
   (Spectre output, warnings) to stderr by swapping `AnsiConsole.Console` for an stderr console.
   Rejected: a separate `agent` subcommand tree (two surfaces to keep in step).
5. **Exit codes are a contract:** 0 ok, 1 invalid spec (file missing, YAML, unknown keys, model
   errors), 2 refused for safety (removals without `--allow-removals`, fixed settings changed,
   target folder not a solution), 3 failed while running (SDK missing, `dotnet` failed,
   generation failed), 64 bad command line (unknown command/option; Spectre's own `-1` is mapped
   by an exception handler). Error codes (`unknown-key`, `invalid-value`, `removal-needs-flag`,
   …) are stable strings in the JSON.
6. **`plan` renders in memory.** `GenerationRunner.Produce` returns the `GeneratedFile`s a model
   yields (the loop that `Run` used to inline), so `plan` lists files to create and generated
   files that would be deleted (and which of those hold hand edits) without touching disk. It does
   not claim per-file "changed" status for existing files, because `dotnet format` rewrites them
   after generation; it reports hand-edited regions that would be kept and ones whose generator
   code has changed (the same warning `apply` prints). `apply --dry-run` is an alias for `plan`.
7. **The guide ships in the tool.** `Guide/architect-luna-guide.md` is an embedded resource printed
   by `architect-luna guide`, so an agent with only the installed tool can learn it. `AGENTS.md`
   summarizes it and links to it; option tables in the guide are checked against
   `SpecVocabulary` by a test.
8. **Scaffolded `AGENTS.md`/`CLAUDE.md` are written once** at scaffold time (like
   `.gitignore`), not regenerated, so a team can extend them.
9. **Editor hint is a relative file.** `spec init`/`spec export` write
   `# yaml-language-server: $schema=./architect-luna.spec.schema.json` and the schema file next to
   the spec, so autocomplete works offline and for private forks. The repo's own samples are
   mapped in `.vscode/settings.json`, so sample files need no edits.

## Invariant check

- [x] Adapter parity preserved: no adapter changes; `plan` reads routes from the shared
      `RouteInference`.
- [x] Core stays framework-free: `SpecSchema` uses System.Text.Json; option values still come from
      the CLI through `SpecVocabulary`.
- [x] Adapters do no file I/O: `Produce` only collects `GeneratedFile`s; `FileWriter` still writes.
- [x] Protected regions survive regeneration: `apply` unchanged; `plan` only reads.
- [x] `HandlerBinding` single-dependency cap: untouched.
- [x] Template gotchas: no template changes.

## Steps

1. **Tracking** — Sprint 2 epic and stories, this plan. Verify: files exist, `sprint-status.yaml`
   parses.
2. **Story 2.2: definition, diagnostics, schema, validate** — `Core/Spec/SpecDefinition.cs`,
   `SpecDiagnostic.cs`, `SpecSchema.cs`, loader/builder changes, `Cli/Commands/SchemaCommand.cs`,
   `ValidateCommand.cs`, `schema/…json`, `.vscode/settings.json`, editor hint in export/init.
   Verify: Core tests (drift, samples against schema, diagnostics) pass.
3. **Story 2.3: one surface** — `Cli/Output/CliOutput.cs`, `PlanCommand.cs`, `apply
   --json/--dry-run`, `GenerationRunner.Produce`, `Core/Spec/SpecPlan.cs`, exception handler,
   descriptions/examples, `spec init`. Verify: E2E through the real CLI for each exit code and
   JSON shape; `--help` reads correctly.
4. **Story 2.1: guide** — embedded guide + `guide` command, root `AGENTS.md`/`CLAUDE.md`,
   scaffolded `AGENTS.md`/`CLAUDE.md`. Verify: guide test vs vocabulary; template/E2E check for the
   scaffolded files.
5. **Story 2.4: skill** — `.claude/skills/architect-luna/SKILL.md` and reference. Verify: Story 2.7.
6. **Story 2.7: prove it** — fresh clone, human flow via `--help`, agent flow via the skill; both
   build and test green. Record in `sprint-2.md`.

## Test plan

- Core.Tests: schema equals committed file; samples (and every `samples/*.yaml`, so track B's new
  ones are covered automatically) validate against it; loader diagnostics carry line/column/code;
  did-you-mean for keys and option values; schema keys equal loader keys; guide option tables
  match the vocabulary; `SpecPlan` endpoints and file plan.
- EndToEnd.Tests: `validate --json` on a good and a bad spec (exit 0/1, JSON parses);
  `plan --json` new vs update and removal refusal (exit 2) writing nothing; `apply --json` on a
  sample (exit 0, stdout is only JSON); scaffolded `AGENTS.md` present; unknown option exits 64.
- Manual: Story 2.7 runs.

## Out of scope

- A UI for editing specs against the schema.
- Publishing the schema at a public URL (the repo file and `architect-luna schema` cover it).
- MCP server wrapping the CLI (possible follow-up; `--json` + exit codes make it thin).

## Outcome (fill in at delivery)

- Shipped on branch `claude/project-thread-rykz5w`: `9835616` (Core: definition, diagnostics,
  schema, endpoints), `d7feb25` (validate, plan, schema, spec init, `--json`, exit codes, help),
  `3b47be0` (guide, AGENTS.md, scaffolded AGENTS.md/CLAUDE.md, E2E), `165af9b` (Claude skill),
  then the Story 2.7 record commit with `handlersToWrite` and doc fixes.
- Verified: Core.Tests 125, Template.Tests 215, E2E `AgentSurfaceTests` + `SpecApplyTests` 5/5;
  human and agent flows from fresh clones build and test green (`sprint-2.md`).
- Deviations: none in design. Added after the agent run: `handlersToWrite` in validate/plan/apply
  output, because bespoke handlers are generated as `NotImplementedException` stubs and nothing
  said so.
- Follow-ups (in `docs/ROADMAP.md`): query result shapes, relationships, enums, read-only fields;
  an MCP server wrapping the CLI.
