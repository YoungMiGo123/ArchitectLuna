# Plan 009: MCP server (any AI agent can use ArchitectLuna)

- **Status:** Done
- **Complexity:** L (new deliverable project and tool command; new transport surface)
- **Author:** Claude (Claude Code)
- **Date started:** 2026-12-22
- **Asked for by:** Martin, 2026-12-22: "an MCP server that can be connected to an AI agent to be able to use it and generate files."

## Summary

A new project, `src/ArchitectLuna.Mcp` (`architect-luna-mcp`, packable as a .NET tool), serves
ArchitectLuna over the Model Context Protocol with the official C# SDK (`ModelContextProtocol`
2.5.0). Agents connect over stdio (Claude Code, Claude Desktop, VS Code) or streamable HTTP and
get the spec workflow as tools: `get_guide`, `get_schema`, `list_samples`, `get_sample`,
`init_spec`, `write_spec`, `validate_spec`, `plan`, `apply`, `export_spec`, `build_solution`; plus
the guide, schema and samples as resources. User docs: `docs/mcp.md`.

## Affected components

| Component | Change |
|---|---|
| `ArchitectLuna.Core`, `.Templates`, adapters, persistence | Unaffected. |
| `ArchitectLuna.Cli` | `SpecExportCommand.Export(root, target, writeSchema)` split out of the command so the server shares it; `SpecInitCommand.SolutionNameFrom` made public. No behaviour change. |
| `ArchitectLuna.Mcp` (new) | `WorkspaceRoots` (path guard), `ArchitectLunaService` (operations → the CLI's JSON documents), `ArchitectLunaTools`, `ArchitectLunaResources`, `ServerSetup`/`Program` (stdio + `--http`). Embeds `samples/*.yaml` and `samples/*/*.yaml`. |
| Tests | New fast project `tests/ArchitectLuna.Mcp.Tests` (guard, tools in-process, real server over stdio); `EndToEnd.Tests/McpServerEndToEndTests` (agent session over stdio through apply and build). |
| Docs | `docs/mcp.md`, README, `AGENTS.md`, the `architect-luna` skill, ROADMAP. |

## Design decisions

1. **In-process, not a CLI wrapper.** The server references `ArchitectLuna.Cli` and calls
   `SpecApplier`, `SpecPlanner`, `ValidateCommand.Validate` and `SpecReports` directly. Results are
   the very JSON documents `--json` prints, so the CLI and the server can't drift, and errors keep
   their `line`/`column`/`path`/`code`/`suggestion`.
2. **stdout is the protocol.** At startup Spectre's console goes to stderr (`CliOutput.UseJson`)
   and `Console.Out` is redirected to stderr; each call swaps in a capturing console, returns what
   the generator printed as `log[]` and echoes it to stderr.
3. **One call at a time.** The generator reports through the static Spectre console, so calls are
   serialised with a semaphore. Fine for one agent per server process.
4. **Workspace guard.** `--root` (repeatable) / `ARCHITECT_LUNA_MCP_ROOTS` / current folder. Every
   path is resolved against the first root and must stay inside a root (symlinks resolved); the
   folder `apply` would write is assessed and checked before anything is written. Violations:
   `outside-workspace`, exit code 2.
5. **Agent-friendly results.** Text JSON for every client plus structured content; `isError` when
   `exitCode` isn't 0. Optional string arguments are plain strings defaulting to `""` so every
   schema is a single `"type": "string"` (portable to clients that reject `["string","null"]`;
   checked with `inspector --strict`).
6. **Long calls.** `apply` and `build_solution` report progress every 5 s when the client sends a
   progress token. `apply`'s `format` defaults to false over MCP (it is the slow step and clients
   often time out at 60 s); the CLI keeps formatting by default.
7. **Language-neutral surface.** Tools speak specs, plans and files, so plan 008's template packs
   and other languages can sit behind the same tools.
8. **HTTP is opt-in and local.** `--http` binds `127.0.0.1:5199` by default, no auth; documented as
   not for public addresses.
9. **`build_solution` included.** Claude Desktop and similar clients can't run commands, so the
   server can build and test what it generated.

## Outcome

- Fast tests: `tests/ArchitectLuna.Mcp.Tests` 22 pass (~1 s). E2E: `McpServerEndToEndTests` passes
  (~70 s: init → write → validate → plan → apply → build → export → plan with no changes).
- Proven with clients that aren't ours: the MCP Inspector CLI (TypeScript SDK) over stdio wrote
  the billing sample, applied it and built and tested the solution through `build_solution`; the
  same over `--http`; `claude mcp list` reports the server Connected.
- Known limits: one call at a time per process; no MCP `roots` negotiation (roots come from
  the command line); HTTP has no authentication.
