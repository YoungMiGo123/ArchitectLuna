# ArchitectLuna MCP server

`architect-luna-mcp` lets any AI agent that speaks the [Model Context Protocol](https://modelcontextprotocol.io)
(Claude Code, Claude Desktop, VS Code, Cursor, your own agent) use ArchitectLuna directly: write a
spec, validate it, preview the plan, generate the whole solution and build it. It runs the same
code as the CLI, in-process (no shelling out to `architect-luna`), so both always agree.

- Project: `src/ArchitectLuna.Mcp` (C#, official `ModelContextProtocol` SDK).
- Transports: **stdio** (default; what Claude Code and Claude Desktop start) and **streamable
  HTTP** (`--http`, served at `<url>/mcp`).
- Plan: `docs/plans/009-mcp-server.md`.

## Install

```bash
# From a checkout: pack it and install it as a global .NET tool
dotnet pack src/ArchitectLuna.Mcp -o ./nupkg
dotnet tool install -g architect-luna-mcp --add-source ./nupkg
architect-luna-mcp --version
```

It has the same version as the `architect-luna` CLI. Update both together (README, *Updating*), and check
that `architect-luna --version` prints the same.

Without installing, build once and run the dll:
`dotnet build ArchitectLuna.slnx`, then `dotnet <repo>/src/ArchitectLuna.Mcp/bin/Debug/net10.0/architect-luna-mcp.dll`.
Don't launch it with `dotnet run`: `dotnet run` prints build output on stdout, which stdio
clients read as protocol messages.

Needs the .NET 10 SDK on the machine (the server runs `dotnet` to scaffold and build solutions).

## Options

```
architect-luna-mcp [--root <folder>]... [--http [--url <url>]]
  --root <folder>  A folder the server may read specs from and write solutions into. Repeat for more.
                   Default: ARCHITECT_LUNA_MCP_ROOTS (path-separator list), else the current folder.
  --http           Serve streamable HTTP at <url>/mcp instead of stdio.
  --url <url>      Address for --http (default http://127.0.0.1:5199).
```

**Workspace guard.** Every path a tool takes is resolved against the first root (when relative)
and must stay inside a root, symbolic links included; the folder `apply` would write the solution
into is checked before anything is written. A path outside gets the error code
`outside-workspace` (exit code 2) and nothing happens.

## Connect it

### Claude Code

```bash
# This project only (Claude Code starts it in the project folder, which becomes the root)
claude mcp add architect-luna -- architect-luna-mcp

# Every project, with an explicit root
claude mcp add --scope user architect-luna -- architect-luna-mcp --root ~/code
```

Or check it into a project as `.mcp.json`:

```json
{
  "mcpServers": {
    "architect-luna": {
      "command": "architect-luna-mcp",
      "args": []
    }
  }
}
```

`claude mcp list` should show `architect-luna ... Connected`. A fresh `apply` takes about a
minute (it restores NuGet packages); if your Claude Code stops tool calls sooner, raise
`MCP_TOOL_TIMEOUT` (milliseconds), e.g. `MCP_TOOL_TIMEOUT=600000 claude`.

### Claude Desktop

Settings → Developer → Edit Config opens `claude_desktop_config.json`
(macOS: `~/Library/Application Support/Claude/`, Windows: `%APPDATA%\Claude\`). Add:

```json
{
  "mcpServers": {
    "architect-luna": {
      "command": "/Users/you/.dotnet/tools/architect-luna-mcp",
      "args": ["--root", "/Users/you/code"]
    }
  }
}
```

Use the full path to the tool (Claude Desktop doesn't load your shell's PATH; on Windows it is
`C:\\Users\\you\\.dotnet\\tools\\architect-luna-mcp.exe`) and always pass `--root`, because
Claude Desktop doesn't start servers in a project folder. Restart Claude Desktop. Claude Desktop
can't run commands, so it uses `write_spec` to save specs and `build_solution` to build.

### Any other MCP client

- **stdio:** command `architect-luna-mcp`, arguments `--root <folder>` (or the dll form above).
  VS Code (`.vscode/mcp.json`): `{"servers": {"architect-luna": {"type": "stdio", "command": "architect-luna-mcp", "args": ["--root", "${workspaceFolder}"]}}}`.
- **HTTP:** run `architect-luna-mcp --http --root <folder>` and point the client at
  `http://127.0.0.1:5199/mcp`. It listens on localhost only by default and has no
  authentication, so don't bind it to a public address.
- **Try it by hand:** `npx @modelcontextprotocol/inspector architect-luna-mcp --root .` opens the
  MCP Inspector; add `--cli --method tools/list` for a terminal-only check.

## Tools

| Tool | What it does | Writes |
| --- | --- | --- |
| `get_guide` | The usage guide (Markdown): spec format, workflow, guardrails, exit codes. | no |
| `get_schema` | The JSON Schema for spec files. | no |
| `list_samples` / `get_sample` | The sample specs that ship with the tool, with their settings. `get_sample` returns the real files: `solution.yaml` and one per feature. | no |
| `init_spec` | A commented starter spec that includes `features/` (+ schema beside it), and an example feature file in the result. `path`, `solution`, `adapter`, `persistence`, `architecture`, `apiStyle`, `overwrite`. | spec |
| `write_spec` | Saves a solution spec or one feature file (`path`, `text`) and validates it. For clients that can't write files. | spec |
| `validate_spec` | Checks a spec (`specPath` or `specText`): every error with line, column, path, code and a suggestion; `warnings` for types and rules it doesn't know; the endpoints; the bespoke handlers to write. | no |
| `plan` | Dry run of `apply`: create/update, model changes, endpoints, every file it would create or delete, kept and stale hand-edited regions, files whose edits outside a region would be lost (`files.overwrittenEdits`), and whether it would stop. | no |
| `apply` | Generates the solution, or updates it when the spec changed. `outputDirectory`, `allowRemovals` (only when the person asked for removals), `format` (run `dotnet format`, default true). Files edited outside a region are copied to `.architect/overwritten/` before they are overwritten. | solution |
| `export_spec` | Writes a spec describing an existing solution (`solutionDirectory`, `path`, `overwrite`). | spec |
| `build_solution` | `dotnet build` (and `dotnet test` with `runTests`) in a solution folder; errors and the end of the output. | build output |

Every tool except `get_guide`/`get_schema` returns one JSON document, as text and as structured
content, in the same shape as the CLI's `--json` output: `command`, `ok`, `exitCode` (0 ok, 1
invalid spec, 2 refused for safety, 3 failed while running, 64 bad input), `errors[]` (`code`,
`message`, `path`, `line`, `column`, `suggestion`), plus the command's own fields. A non-zero
exit code also sets the result's `isError`. What the generator printed while running comes back as
`log[]`. `apply` and `build_solution` send progress notifications every 5 seconds to clients that
ask for progress.

The tools talk in spec files and plans, not .NET specifics, so the same surface fits when the
engine grows template packs and other target languages.

## Resources

- `architect-luna://guide` (Markdown) and `architect-luna://schema` (JSON Schema).
- `architect-luna://samples/{name}`, e.g. `architect-luna://samples/billing.yaml`.

## A typical agent session

```text
get_guide                                   → learn the spec format (once)
init_spec { path: "solution.yaml", solution: "Shop", persistence: "efcore-postgres" }
write_spec { path: "features/products.yaml", text: "<one feature>" }   (or write the files directly)
write_spec { path: "features/orders.yaml", text: "<one feature>" }
validate_spec { specPath: "solution.yaml" }     → fix errors[] until ok
plan { specPath: "solution.yaml" }              → show the person what will be created
apply { specPath: "solution.yaml" }             → root: <workspace>/Shop
build_solution { solutionDirectory: "Shop", runTests: true }
```

To change the solution later: edit the spec, `plan`, `apply`. Removals need `allowRemovals: true`,
which an agent should only pass after showing the person `plan` with `allowRemovals: true`.

## Tests

- `tests/ArchitectLuna.Mcp.Tests` (fast, about a second): the workspace guard, every tool's
  results and error shapes in-process, and the real server process over stdio with the official
  MCP client (handshake, tool and resource lists, init → validate → plan).
- `tests/ArchitectLuna.EndToEnd.Tests/McpServerEndToEndTests.cs` (slow): an agent session over
  stdio, init → write → validate → plan → apply → build_solution, then export_spec and plan again
  with no changes.
