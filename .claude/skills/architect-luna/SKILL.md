---
name: architect-luna
description: Build or change a .NET API solution with the ArchitectLuna CLI from a plain-language description. Turns "an API for invoices and customers, on Postgres" into a spec file, validates it, previews the plan, applies it, then builds and tests the generated solution and reports the endpoints. Also use it to change an existing ArchitectLuna solution (add an entity, a field, a rule, a command or query) through its spec. Invoke with the description as the argument, e.g. /architect-luna a billing API with invoices, line items and customers, EF Core on Postgres.
---

# /architect-luna: description in, building solution out

The request is: `$ARGUMENTS`

You drive the `architect-luna` CLI exactly as a person would, but through its machine-readable
surface: `--json` output and exit codes. The tool's own guide is the authority on the spec
format; this skill is the procedure. `references/spec-patterns.md` has worked examples.

## 0. Find the CLI (or the MCP server)

If the `architect-luna` MCP server is connected (its tools show up as `mcp__architect-luna__*`),
you can use it instead of the shell: `validate_spec`, `plan`, `apply` and `build_solution` return
the same JSON as `--json` below, and `write_spec` saves the spec. Paths must be inside the server's
`--root` folder. Everything else in this skill holds the same way. See `docs/mcp.md`.

Otherwise use the first that works, and keep using it as `$AL` below:

1. `architect-luna --version` (installed tool): `AL="architect-luna"`.
2. Inside the ArchitectLuna repo: from the repo root run `dotnet build ArchitectLuna.slnx -v q`
   once, then `AL="dotnet $PWD/src/ArchitectLuna.Cli/bin/Debug/net10.0/architect-luna.dll"`.
3. `dotnet run --project <repo>/src/ArchitectLuna.Cli --` (slower; builds each time).

If none works, stop and say the .NET 10 SDK or the tool is missing. If anything about the spec
format is unclear, run `$AL guide` and read it; don't guess.

## 1. Understand the request

Pull out: the solution name, the features (plural groups), the entities in each (singular),
their fields and types, validation rules, and anything beyond CRUD (bespoke commands such as
"void an invoice", queries such as "search by customer"). Every entity already gets Create,
Update, Delete, GetById and a paged GetAll: don't list those as commands or queries.

Settings, if the request doesn't say:
- `persistence`: `in-memory` unless a database is named ("Postgres" → `efcore-postgres`,
  "SQL Server" → `efcore-sqlserver`, "document store/Marten" → `marten`).
- `adapter`: `mediator` unless Wolverine is named. `architecture`: `clean-architecture` unless
  "vertical slice"/"single project" is asked for. `apiStyle`: `minimal-api` unless "controllers".
- Money: `long` cents with `GreaterThan(0)`, or `decimal` if they say decimal. Emails: a field
  named `Email` gets `EmailAddress()` automatically. Optional fields: `Type?`.

Things the request implies but the spec can't say directly (see the guide's *What you get*):
- A state change ("cancel with a reason"): add the nullable fields it sets to the entity
  marked `readOnly: true` (`CancelledAt: DateTimeOffset?`), so a normal PUT can't undo them, plus an `update` command.
- "X's Ys" ("a practitioner's appointments"): a query in the Ys feature with an `<X>Id` param and
  a REST-style `route`, e.g. `/api/v1/appointments/by-practitioner/{practitionerId}`.
- A calculation that stores nothing ("quote a price"): a command with `kind: action` and `returns`.
- "No two may have the same" (serial numbers, usernames): `unique: true` on the field; a duplicate answers 409.
- A field they search or sort by (a date, a status): `index: true`.
- "Rename X to Y" on an existing field: `{ name: Y, type: <same type>, renamedFrom: X }`, never a removal plus an addition (that drops the column with its data).
- "Rename entity X to Y": `- name: Y` with `renamedFrom: X` in the same feature, and change every `references: X` and `returns: X` to Y in the same edit; the table and its rows are kept.
- In a handler you write, build an entity's result with `XResult.From(entity)` or `.Select(XResult.Projection)`, not `new XResult(...)`, so it survives field changes.
- Links between entities are `Guid` `<Entity>Id` fields with `references: <Entity>` (existence is checked).
  Each link is also a filter on the entity's list (`GET /api/v1/vehicles?customerId=...`), so don't add a
  "list X for Y" query.
- Bookings, rentals, shifts and the like that must not overlap: `noOverlap: { from: StartsAt, to: EndsAt, per: <Group>Id }`
  on the entity (`endTaken: true` for whole days). Don't write the overlap check or constraint by hand.
- "Starts as / unless stated otherwise": `default: Open` on the field; add `readOnly: true` when clients may not set it.
- A fixed set of values (a status, a type): `{ name: Status, type: enum, values: [Open, Closed] }`; elsewhere use it as `<Entity>Status`.

Ask the person only when a wrong guess would change what gets built in a way that's costly to
undo (for example, which database, or whether two things are one entity or two). Otherwise pick
the sensible default and say which in your summary.

## 2. Write the spec

- New solution: **one file per feature**. In the working folder (or the path they gave) write
  `features/<feature>.yaml` for each feature, or `features/<module>/<feature>.yaml` when it has a module, then
  `solution.yaml` with the settings and `include: [features]`. Start `solution.yaml` with
  `# yaml-language-server: $schema=./architect-luna.spec.schema.json` and run
  `$AL schema --output architect-luna.spec.schema.json` beside it so editors can check it.
  Use a single file only if the person asks for one.
  (`$AL spec init solution.yaml --solution <Name>` writes a starter with an example in `features/`: replace
  or delete the example.)
- Existing solution: keep its layout and edit its spec (usually `architect.yaml` in the solution root). If it has
  none, run `$AL spec export` inside the solution first, then edit that.
- Write only what differs from the defaults if the person is happy with defaults; spell options
  out when they asked for something specific, so the spec documents it.

## 3. Validate until clean

```bash
$AL validate <spec> --json
```

Exit 0: go on. Exit 1: read `errors[]`. Each has `code`, `path` (e.g.
`features[0].entities[1].fields[2]`), `line`, `column`, `message` and often `suggestion` (the
key or value you probably meant). Fix every error in one pass, then validate again. `warnings` has the
same shape: fix an `unknown-type` or `unknown-rule` that is a typo, and leave the person's own types. Stop after
three rounds that don't converge and show the person the remaining errors.

`warnings[]` with `sdk-missing` means the target framework's SDK isn't installed: `apply` would
fail with exit 3. Switch `framework` to an installed one only if the person agrees.

## 4. Preview

```bash
$AL plan <spec> --json            # add --output <folder> for a new solution elsewhere
```

Check `action` (`create`/`update`), `changes`, `endpoints` and `files`. `exitCode` is what
`apply` would return:
- 0: safe to apply.
- 2 with `removal-needs-flag`: the spec removes things. **Do not add `--allow-removals` on your
  own.** Show the person `changes.removed` and the files to delete (`files.delete`, with
  `handEdited`), and apply with `--allow-removals` only after they say yes.
- 2 with `fixed-setting-changed`: the spec changes a setting fixed at creation (adapter,
  persistence, architecture, apiStyle, framework, solutionFormat, solution). Put it back, or tell
  the person this needs a new solution.
- 2 with `target-exists`: the folder is taken by something that isn't an ArchitectLuna solution;
  pick another `--output` folder.

## 5. Apply, build, test

```bash
$AL apply <spec> --json [--output <folder>]
dotnet build <root>
dotnet test <root>
```

`root` and the exact build/test commands are in the apply result (`root`, `next`). Generation
can take a few minutes on a first run (it restores NuGet packages). If `files.staleRegions` is not
empty, tell the person which hand-edited regions need a manual merge. If `plan` lists
`files.overwrittenEdits`, somebody edited generated code outside a region: tell the person before you
apply. `apply` keeps copies in `.architect/overwritten/`.

If the build or tests fail, read the errors. Fix the spec and re-apply when the cause is in the
spec (a type that doesn't exist, a bad rule). Don't patch generated files outside
`// <architect:region>` blocks: the next apply overwrites them.

## 6. Report

Tell the person, briefly: the solution and where it is, the settings you chose (and which were
defaults), the endpoints (method and route, from `plan`/`validate`), and that it builds and its
tests pass. Be exact about what that means:
- CRUD for every entity works now.
- Every operation in `handlersToWrite` (the bespoke commands and queries) is a stub that answers
  500 until its handler body is written inside its `// <architect:region name="handler-body">`.
  Name them, and offer to write them (inside the regions only).
- The generated tests are smoke tests (startup, health); they don't cover business logic.

Mention the spec file: changing it and running `apply` again is how the solution evolves.

## Rules

- Never pass `--allow-removals` without the person's yes for those specific removals.
- Never hand-edit `.architect/model.yaml` or `.architect/manifest.json`, or generated code outside
  protected regions.
- Never delete a solution folder to "start fresh" without asking.
- Exit codes: 0 ok, 1 invalid spec, 2 refused for safety, 3 failed while running (SDK, dotnet,
  generation), 64 bad command line.
