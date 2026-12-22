# ArchitectLuna user guide

ArchitectLuna turns one YAML file describing an API (a **spec**) into a complete .NET solution:
projects, endpoints, handlers, validation, storage, Docker, tests. Edit the spec and apply it
again, and the solution follows, keeping the code you wrote by hand.

This guide is for people using the tool and for AI agents driving it. Agents can also run
`architect-luna guide`, which prints a compact version written for them; every generated solution
carries its own `AGENTS.md`; and [`docs/mcp.md`](../mcp.md) sets up the MCP server. If you're
changing the tool itself, read [`AGENTS.md`](../../AGENTS.md) and [`ARCHITECTURE.md`](../ARCHITECTURE.md) instead.

## Reading order

1. [Getting started](getting-started.md): install on macOS, Windows or Linux, first spec, first
   running API. Ten minutes.
2. [The sample gallery](../../samples/README.md): twenty specs and a script that generates their
   solutions. Find the one closest to what you want and copy it.
3. [Spec reference](spec-reference.md): every key, value, default, field type and rule, and how
   routes are chosen.
4. [Workflows](workflows.md): changing a spec, keeping your own code, removals and backups,
   bringing an existing project over, databases and migrations, every command, using it from CI or
   an agent.
5. [Cookbook](cookbook.md): short answers to "how do I…".
6. [Troubleshooting](troubleshooting.md): real error messages and the fix for each.
7. [Known limits](known-limits.md): what the tool doesn't do yet and how to get there anyway.
8. [Extending templates](extending-templates.md): changing what every generated solution looks
   like.

## Concepts in five minutes

**Spec.** The YAML file you write: solution options plus features, entities, fields, rules, and
any extra commands and queries. It's the source of truth. Usually `something.yaml` next to the
solution, or `architect.yaml` inside it.

**Feature.** A group of related operations sharing a URL prefix and a folder: `Invoices` →
`/api/v1/invoices` and `Features/Invoices/`.

**Entity.** Data a feature owns (`Invoice` with its fields). Each entity gets five operations,
Create, Update, Delete, GetById and a paged GetAll, with working storage code. Everything is
generated outward from the entity: command, handler, validator, mappings, endpoint, entity class,
database mapping.

**Bespoke command or query.** An operation that isn't CRUD (`VoidInvoice`, `SearchInvoices`). The
tool generates its whole slice with a placeholder handler; you write what it does.

**Options.** How the solution is built: the adapter (Mediator or Wolverine dispatch requests to
handlers), persistence (in-memory, EF Core with PostgreSQL or SQL Server, Marten, or none),
architecture (Clean Architecture in four projects, or vertical slice in one), API style (minimal
APIs or controllers), framework and solution file format. They're fixed once the solution exists;
none of them changes routes or JSON.

**apply.** `architect-luna apply <spec>` creates the solution the first time and updates it after.
It checks the whole spec first and writes nothing if anything is wrong, lists what changed, and
refuses to delete anything unless you pass `--allow-removals`.

**Model and manifest.** Inside each solution, `.architect/model.yaml` is the expanded model the
tool built from the spec (CRUD included), and `.architect/manifest.json` lists the files the tool
generated. Both are the tool's bookkeeping: read them, don't edit them.

**Protected region.** The block between `// <architect:region name="handler-body">` and
`// </architect:region>` in every handler. Code you write there survives every later `apply`.
Everything else in a generated file is rewritten. Files the tool scaffolded once (`Program.cs`,
settings, Docker) and files you add are never rewritten.

**Responses.** Success answers wrap the result:
`{"success": true, "payload": ..., "error": null}`. Errors are RFC 7807 Problem Details
(`application/problem+json`) with `type`, `title`, `status`, `detail`, `instance`, a `code`, the
`traceId` and `correlationId`, and per-field `errors` for validation: 400 for validation and
unreadable input, 404 not found, 409 conflict, 500 anything else.

**Validation.** Each command has a generated FluentValidation validator, and validation runs in
the request pipeline before the handler (a Mediator pipeline behavior, or Wolverine's FluentValidation
middleware), so endpoints, controllers and handlers never call validators themselves.

## The two-minute version

```bash
# install (from a clone of this repository)
dotnet pack src/ArchitectLuna.Cli/ArchitectLuna.Cli.csproj -c Release -o ./nupkg
dotnet tool install --global --add-source ./nupkg architect-luna

# check a sample spec, then make a solution from it, build it, run it
architect-luna validate samples/minimal/solution.yaml --endpoints
architect-luna apply samples/minimal/solution.yaml -o /tmp/demo
cd /tmp/demo/TodoApi && dotnet build && dotnet run --project src/TodoApi.Api
# open http://localhost:23134/swagger
```
