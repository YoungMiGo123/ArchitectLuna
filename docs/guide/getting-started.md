# Getting started

This page takes you from nothing to a running API in about ten minutes, on macOS, Windows or
Linux. Every command here was run while writing it (on Linux; the macOS and Windows install
lines are the standard ones for those systems).

You need:

- the **.NET 10 SDK** (the tool and the code it generates both target .NET 10),
- a copy of this repository (the team NuGet feed is private, so most people install from source),
- optionally **Docker**, to run the samples that use PostgreSQL or SQL Server.

## 1. Install the .NET 10 SDK

| System | Command |
|---|---|
| macOS (Homebrew) | `brew install --cask dotnet-sdk` |
| macOS (installer) | download the .NET 10 SDK installer from https://dotnet.microsoft.com/download |
| Windows (winget) | `winget install Microsoft.DotNet.SDK.10` |
| Ubuntu 24.04 and newer | `sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0` |
| Any Linux, no root | `curl -sSL https://dot.net/v1/dotnet-install.sh \| bash -s -- --channel 10.0` |

Check it worked:

```bash
dotnet --list-sdks          # one line should start with 10.
```

## 2. Install `architect-luna`

From the root of your clone of this repository:

```bash
dotnet pack src/ArchitectLuna.Cli/ArchitectLuna.Cli.csproj -c Release -o ./nupkg
dotnet tool install --global --add-source ./nupkg architect-luna
```

The second command puts `architect-luna` in your global tools folder. If your terminal then says
"command not found", add that folder to your `PATH`:

| System | Tools folder | Add it to PATH |
|---|---|---|
| macOS (zsh) | `~/.dotnet/tools` | `echo 'export PATH="$PATH:$HOME/.dotnet/tools"' >> ~/.zprofile` then open a new terminal |
| Linux (bash) | `~/.dotnet/tools` | `echo 'export PATH="$PATH:$HOME/.dotnet/tools"' >> ~/.bashrc` then open a new terminal |
| Windows | `%USERPROFILE%\.dotnet\tools` | the installer adds it; open a new terminal |

Check it worked:

```bash
architect-luna --version
architect-luna --help
```

If you also installed the MCP server ([docs/mcp.md](../mcp.md)), it has the same version: update both together.

**After pulling new changes** to this repository, reinstall so you get them:

```bash
dotnet pack src/ArchitectLuna.Cli/ArchitectLuna.Cli.csproj -c Release -o ./nupkg
dotnet tool uninstall --global architect-luna
dotnet tool install --global --add-source ./nupkg architect-luna
```

(Uninstall-then-install is needed because the version number only changes when someone bumps
`<Version>` in `ArchitectLuna.Cli.csproj`, and `dotnet tool update` skips a same-version package.)

**Without installing**, you can run the tool straight from the repository. Everything after `--`
goes to the tool:

```bash
dotnet run --project src/ArchitectLuna.Cli -- apply samples/minimal/solution.yaml -o /tmp/try
```

The team feed (see the main [README](../../README.md#installing)) is the other option if you
have Azure Artifacts credentials.

## 3. Write a spec

Make an empty folder anywhere and create `todo.yaml` in it:

```yaml
solution: TodoApi

features:
  - name: Todos
    entities:
      - name: Todo
        fields:
          - Title: string
          - Done: bool
```

(Or let the tool start one for you: `architect-luna spec init todo.yaml --solution TodoApi` writes
a commented starter spec, with an example feature in `features/`. One file per feature is the layout to use for
anything real: see [include](spec-reference.md#include).)

That's a complete spec. Everything not written takes its default: Mediator, in-memory storage
(no database needed), Clean Architecture, minimal APIs, .NET 10, a `.slnx` solution file. The
[spec reference](spec-reference.md) lists every key.

## 4. Check it and apply it

```bash
architect-luna validate todo.yaml --endpoints   # lists any mistakes, and the routes you'll get
architect-luna apply todo.yaml
```

This takes about a minute the first time (it creates projects, restores NuGet packages and runs
`dotnet format`). It ends with:

```
Created TodoApi at /your/folder/TodoApi from todo.yaml: 1 feature(s) and 1 entity(s) (adapter: mediator,
persistence: in-memory, architecture: clean-architecture, api-style: minimal-api, framework: net10.0,
solution format: slnx).
```

The solution is in `./TodoApi`, next to the spec. Use `-o <folder>` to put it somewhere else.

## 5. Run it

```bash
cd TodoApi
dotnet build
dotnet run --project src/TodoApi.Api
```

The API listens on http://localhost:23134. In a second terminal:

```bash
curl -s -X POST http://localhost:23134/api/v1/todos -H 'Content-Type: application/json' \
     -d '{"title":"Write the docs","done":false}'
# {"success":true,"payload":{"id":"6f1c..."},"error":null}

curl -s http://localhost:23134/api/v1/todos
# {"success":true,"payload":{"items":[{"id":"6f1c...","title":"Write the docs","done":false}],"page":1,"pageSize":20,...},"error":null}
```

Or start it with the .NET Aspire app host, which also opens a dashboard with logs and traces (the
solution's own `README.md` has the address and login details):

```bash
dotnet run --project src/TodoApi.AppHost
```

Also try http://localhost:23134/swagger in a browser (every endpoint, with a "Try it out" button)
and http://localhost:23134/health.

On Windows PowerShell, `curl` is an alias for a different command; use `curl.exe` with the same
arguments, or use Swagger.

## 6. Change it

Add a field to the spec, for example a due date:

```yaml
        fields:
          - Title: string
          - Done: bool
          - DueOn: DateOnly?
```

Run the same command again from the folder that holds `todo.yaml`:

```bash
architect-luna apply todo.yaml
```

It lists what changed (`added: field Todos.Todo.DueOn`) and regenerates the affected files. That
loop, edit the spec and apply again, is the whole workflow. [Workflows](workflows.md) covers what
happens to your own code, how removals work, and how to bring an existing project over.

## Where next

- Browse [`samples/`](../../samples/README.md): twenty specs you can generate and run, from the smallest spec to a clinic booking system and a ledger.
- [Spec reference](spec-reference.md): every key, type, default and rule.
- [Cookbook](cookbook.md): short answers to "how do I…".
- [Troubleshooting](troubleshooting.md): real error messages and what to do about them.
