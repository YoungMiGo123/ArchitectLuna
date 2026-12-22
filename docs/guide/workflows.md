# Workflows

How to use ArchitectLuna day to day: starting a project, changing it, keeping your own code,
removing things, bringing an existing project over, and working with a database. Each workflow
has a matching sample you can read in [`samples/`](../../samples/README.md).

- [Start a new project](#start-a-new-project)
- [Change the spec and apply again](#change-the-spec-and-apply-again)
- [Keep your own code](#keep-your-own-code): what the tool owns and what you own
- [Remove things](#remove-things-and-what-gets-backed-up)
- [Bring an existing project over](#bring-an-existing-project-over-spec-export)
- [Work command by command](#work-command-by-command)
- [Databases and migrations](#databases-and-migrations)
- [Run the generated tests](#run-the-generated-tests)
- [Use it from a script, CI or an AI agent](#use-it-from-a-script-ci-or-an-ai-agent)

## Start a new project

1. Copy the sample closest to what you want, or start from the smallest one:

   ```bash
   cp samples/minimal/solution.yaml ~/src/todo.yaml
   ```

2. Edit `solution:` and `features:`. Pick the options (`adapter`, `persistence`, …) now: they
   can't change once the solution exists. The [spec reference](spec-reference.md) explains each.

3. Check it, see what it will do, then apply it:

   ```bash
   cd ~/src
   architect-luna validate todo.yaml --endpoints   # every problem at once, plus the routes; writes nothing
   architect-luna plan todo.yaml                   # what apply would create; writes nothing
   architect-luna apply todo.yaml                  # creates ~/src/TodoApi
   ```

   Starting from nothing instead of a sample, `architect-luna spec init todo.yaml --solution TodoApi`
   writes a commented starter spec, an example feature in `features/` and the JSON Schema for editor autocomplete.

   `-o <folder>` puts the solution in `<folder>/<solution>` instead of next to the spec.

4. Build and run:

   ```bash
   cd TodoApi
   dotnet build
   dotnet run --project src/TodoApi.Api     # http://localhost:23134/swagger
   ```

**Where to keep the spec.** Either next to the solution folder (as above), or inside it. After
`spec export`, or if you move it there, the spec lives in the solution root as `architect.yaml`,
and `architect-luna apply architect.yaml` run from the solution root updates that solution.
`apply` decides which solution to update like this: if the spec's own folder contains
`.architect/model.yaml`, that folder is the solution; otherwise it is `<output or spec folder>/<solution>`.

## Change the spec and apply again

Edit the spec and run the same `apply` command (`plan` first if you want to see the changes
without writing anything). The tool rebuilds the whole model from the spec,
compares it with the solution's current model, prints what changed, and regenerates.

```
$ architect-luna apply events.yaml
Generated 108 file(s) using the 'mediator' adapter (persistence: InMemory).
Updated EventsApi from events.yaml:
  added: field Events.Event.Capacity
  added: entity Events.Session
  added: query Events.ListUpcomingEvents
  added: field Speakers.Speaker.Email
```

If nothing changed it says `EventsApi already matches events.yaml; regenerated with no model changes.`
and no file changes.

What you can change freely: features, entities, fields, rules, bespoke commands and queries,
`apiVersion` and `database.applyMode`. What you can't: `solution`, `adapter`, `persistence`, `architecture`,
`apiStyle`, `framework`, `solutionFormat`. To change one of those, make a new solution from the
edited spec in another folder and move your hand-written code across (see
[known limits](known-limits.md#switching-adapter-persistence-or-layout)).

The [flow-evolve-spec sample](../../samples/flow-evolve-spec/) runs this loop three times and
shows the full output of each step.

## Keep your own code

The tool writes two kinds of files and never touches a third.

| Files | Who owns them | What `apply`/`generate` does |
|---|---|---|
| **Generated files**: everything under `Features/` (commands, queries, handlers, validators, mappings, contracts, endpoints or controllers), entity/document classes, and the storage files (`InMemoryStore.cs`, the `DbContext` and its factory, `PersistenceRegistration.cs`). Listed in `.architect/manifest.json`. | the tool | rewritten from the model every time, **except** the inside of `// <architect:region ...>` blocks |
| **Scaffolded files**: `Program.cs`, the `*DependencyInjection.cs` files, middleware, `Result`/`Error` types, `appsettings*.json`, `Dockerfile`, `docker-compose.yml`, `.csproj` files, test projects, docs. Written once when the solution is created. | you | never rewritten |
| **Your own files**: anything you add, anywhere. | you | never touched |

So:

- **Business logic goes inside a handler's region.** Every handler has one:

  ```csharp
  public async ValueTask<Result<VoidInvoiceResult>> Handle(VoidInvoiceCommand message, CancellationToken cancellationToken)
  {
      // <architect:region name="handler-body">
      throw new NotImplementedException();
      // </architect:region>
  }
  ```

  Replace what's between the markers. Your text is kept on every later `apply`, even when the
  generator's own code for that region changes. Keep the two marker lines as they are.

- **When the generator's code for an edited region changes** (for example you add a field and
  the CRUD handler would now set it), your version is kept and `apply` warns, naming the file and
  region:

  ```
  Warning: these hand-edited regions were kept, but the generator's own code for them has changed since you edited them
  (for example a new field that your custom code doesn't handle yet). Review and merge by hand:
    - src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs (region 'handler-body')
  ```

  Open the file, add the new field to your code yourself, and you're done. Whitespace-only edits
  (such as running `dotnet format`) don't count as edits.

- **Anything that isn't a handler body goes in your own files.** Extra services, domain logic,
  helpers, extra endpoints: put them in new files (a `Domain/Services/` folder, an endpoint or
  controller of your own). Extra validation goes in the spec's `rules`; a validator class of your
  own is also picked up by the pipeline, because validators are registered from the assembly. Register services in the
  scaffolded `*DependencyInjection.cs` files, which the tool never rewrites.

- **Don't edit generated files outside a region**: the next `apply` overwrites
  those edits. `plan` lists the files, and `apply` copies each to `.architect/overwritten/` first. If you need a different shape everywhere (another base class, extra
  attributes), change the template instead: [extending templates](extending-templates.md).

- **Commit before you apply**, so `git diff` shows exactly what the tool changed.

## Remove things (and what gets backed up)

Removing a feature, entity, field, command or query from the spec stops `apply` with a list,
without writing anything:

```
The spec removes these, which deletes their generated code. Nothing was changed. If you go ahead, files with
hand-edited code are copied to .architect/removed/ first:
  - field Events.Session.SpeakerId is no longer in the spec. Removing it takes it out of the entity, its requests,
responses and validation. Its data is only in memory, so it is gone when the app restarts. To allow it: --allow-removals
(CLI) or allowRemovals: true (MCP).
  - feature Speakers is no longer in the spec. Removing it deletes all its entities, commands, queries and endpoints. Its
data is only in memory, so it is gone when the app restarts. To allow it: --allow-removals (CLI) or allowRemovals: true
(MCP).
```

Run it again with `--allow-removals` to go ahead:

```bash
architect-luna apply events.yaml --allow-removals
```

Generated files that are no longer produced are deleted, and `apply` lists any it backed up:

```
Removed 33 generated file(s) that are no longer in the model.
  - src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs had hand-edited code; a copy was
kept at .architect/removed/src/EventsApi.Application/Features/Speakers/CreateSpeaker/CreateSpeakerHandler.cs.
```

Any file whose region you had edited is copied first to `.architect/removed/<same path>`, so nothing you wrote is lost; copy
what you need back out, then delete the folder. Removing a field doesn't delete files, it changes
them, so edited regions are kept and you get the stale-region warning above.

Renaming something counts as removing the old name and adding the new one.

## Bring an existing project over (`spec export`)

A solution built with `new api` and `add ...` commands has no spec yet. From its root:

```bash
architect-luna spec export                 # writes ./architect.yaml
architect-luna apply architect.yaml        # "already matches": the spec describes it exactly
```

The exported spec lists the solution options, features, entities with their fields and rules,
and bespoke commands and queries; CRUD operations are left out because entities produce them.
From then on edit `architect.yaml` and apply it. `spec export other.yaml` writes somewhere else,
and `--force` overwrites an existing file.

The [flow-cli-to-spec sample](../../samples/flow-cli-to-spec/) builds a solution command by
command and then exports it.

## Work command by command

The spec is the recommended way. These are all the commands; the ones after `guide` act on the
solution in the current folder (or a parent of it) and are the older one-change-at-a-time style:

| Command | What it does |
|---|---|
| `architect-luna validate <spec> [--endpoints] [--json]` | Check a spec; writes nothing. |
| `architect-luna plan <spec> [-o …] [--allow-removals] [--json]` | What `apply` would do, and its exit code; writes nothing. |
| `architect-luna apply <spec> [-o …] [--allow-removals] [--no-format] [--json]` | Create or update the solution. |
| `architect-luna spec init [path] [--solution …] [--adapter …] …` | Write a commented starter spec and its schema. |
| `architect-luna spec export [path] [--force]` | Write a spec from an existing solution. |
| `architect-luna schema [--output file]` | Print or write the JSON Schema for specs. |
| `architect-luna guide` | Print the usage guide (the same text an agent reads). |
| `architect-luna new api <Name> [--adapter …] [--persistence …] [--architecture …] [--api-style …] [--framework …] [--solution-format …] [--database-apply-mode …]` | Create an empty solution (same options as the spec, written as flags). |
| `architect-luna add feature <Feature>` | Add a feature. |
| `architect-luna add entity <Feature> <Entity> --field Name:Type ... [--rule Field:Rule ...] [--yes]` | Add an entity with CRUD. `--yes` creates the feature if it's missing. |
| `architect-luna add field <Feature> <Entity> <Name:Type>` | Add a field and regenerate. |
| `architect-luna update entity <Feature> <Entity> --add-field Name:Type ...` | Same as `add field`, several at once. |
| `architect-luna add command <Feature> <Name> [--kind create\|update\|delete] [--field …] [--rule …]` | Add a bespoke command. |
| `architect-luna add query <Feature> <Name> [--param Name:Type ...]` | Add a bespoke query. |
| `architect-luna add crud <Feature> <Entity>` | Put back any CRUD operations missing for an existing entity. |
| `architect-luna generate` | Render the model into C#. Needed after `add feature`/`entity`/`command`/`query`. |
| `architect-luna sync entity <Feature> <Entity>` | Regenerate one entity's files (after editing `.architect/model.yaml` by hand). |
| `architect-luna config set database.applyMode <mode>` | Change the apply mode. |

Every command has `--help`. Don't mix the two styles on one solution without care: `apply`
makes the solution match the spec, so something added with `add ...` but missing from the spec
is a removal on the next `apply`. After using `add ...`, either add the same thing to the spec or
run `spec export --force` to rewrite the spec from the solution.

## Databases and migrations

The `efcore-postgres`, `efcore-sqlserver` and `marten` solutions include the database in
`docker-compose.yml`, which also hands the API its connection string. For running the API
outside Docker, `src/<Solution>.Api/appsettings.Development.json` has one pointing at that database on
`localhost`; the `ConnectionStrings__Default` environment variable overrides it (the AppHost sets it for you).

**The quickest way to a working API with a database** is the AppHost (`dotnet run --project
src/ClinicBooking.AppHost`) or Docker:

```bash
cd ClinicBooking
docker compose up --build        # PostgreSQL, then the migrations, then the API
```

or, with the database running elsewhere, run the API yourself:

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=clinic;Username=postgres;Password=postgres"
dotnet run --project src/ClinicBooking.Migrations   # creates or updates the tables, then exits
dotnet run --project src/ClinicBooking.Api
```

(On Windows PowerShell: `$env:ConnectionStrings__Default = "..."`.)

`/health` answers as soon as the process is up; `/health/ready` only when the database is
reachable.

**The Migrations project.** Only `src/<Solution>.Migrations` changes the schema. The AppHost and
`docker compose` run it before the API; a pipeline runs it before the deploy, with
`ConnectionStrings__Default` set (or builds it as an image: `docker build --target migrations .`).
The API never changes tables. It checks at startup, and stops with the command to run if the
database is behind.

*EF Core:* `apply` adds a migration to `src/<Solution>.Migrations/Migrations` whenever an entity
changes, and warns when it drops a column or table. Read it, commit it, run the project. After
changing a mapping by hand, add one yourself:

```bash
dotnet tool restore
dotnet ef migrations add AddMyIndex --project src/ClinicBooking.Migrations
```

*Marten:* the project applies Marten's own table changes, then runs the `.sql` files in
`src/<Solution>.Migrations/Scripts` with [grate](https://grate-devs.github.io/grate/): `up` once each,
`views` and `functions` when they change. Marten owns its `mt_doc_*` tables: indexes and constraints you
add there are kept, but a column it doesn't know is dropped with its data.

**Solutions created before the Migrations project** keep working as they did: `on-startup` lets the API
create the tables (or apply EF Core migrations you added), and `apply` warns when an entity change
needs a migration.

## Run the generated tests

Each solution comes with xUnit test projects that build and pass from the start (a health check
test through the real HTTP pipeline, plus smoke tests):

```bash
dotnet test
```

They're scaffolded files, so add your own tests to them freely.

## Use it from a script, CI or an AI agent

Nothing prompts when input or output is redirected (`add entity` asks only in a terminal, when
the feature is missing and `--yes` wasn't given). `validate`, `plan` and `apply` take `--json`
and then print exactly one JSON document on stdout, with progress and warnings on stderr:

```bash
architect-luna validate todo.yaml --json
```

```json
{
  "command": "validate",
  "ok": false,
  "exitCode": 1,
  "errors": [
    { "code": "unknown-key", "message": "unknown key 'adaptor'. ...", "path": "spec",
      "line": 2, "column": 1, "suggestion": "adapter", "text": "..." }
  ],
  "...": "solution, settings, summary, endpoints, handlersToWrite"
}
```

Exit codes are the same for people and machines:

| Code | Meaning | What to do |
|---|---|---|
| 0 | ok | |
| 1 | the spec or the command line input is invalid | fix the listed errors; nothing was written |
| 2 | refused for safety: removals without `--allow-removals`, a fixed setting changed, a folder in the way | decide; re-run with the flag only if the removal is intended |
| 3 | failed while running (e.g. the .NET 11 SDK is missing) | read the message |
| 64 | bad command line | check `--help` |

A safe loop for a person, a CI job or an agent:

1. Write or edit the spec (`spec init` to start; copy the closest sample if one fits).
2. `architect-luna validate <spec> --json` until `ok` is true.
3. `architect-luna plan <spec> --json`: check the changes and endpoints. Exit code 2 means
   something would be removed or a fixed setting changed; only a person should decide to add
   `--allow-removals`.
4. `architect-luna apply <spec> --json`.
5. If a stale-region warning appeared, open each named file and merge by hand.
6. `dotnet build` and `dotnet test` in the solution. The `handlersToWrite` list in the JSON names
   the placeholder handlers still to fill in.

`architect-luna guide` prints the agent-oriented usage guide, and every generated solution has
its own `AGENTS.md` and `CLAUDE.md`. Agents that speak the Model Context Protocol (Claude Code,
Claude Desktop and others) can use the `architect-luna-mcp` server instead of the command line:
see [`docs/mcp.md`](../mcp.md). Use `--no-format` while iterating (formatting adds about a
minute) and drop it for the final run, and never edit generated files outside a region.
