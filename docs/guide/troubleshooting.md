# Troubleshooting

Real messages from `architect-luna`, what they mean and what to do. `apply` checks everything
before it writes, so after any of the spec errors below nothing on disk has changed: fix the
spec and run the same command again.

Search this page for a few words of the message you got. Errors from a generated API are Problem
Details; their `traceId` and `correlationId` also appear in the API's log next to the exception. The exit code tells you the kind of
problem: `0` ok, `1` the spec (or the command's input) is invalid, `2` refused for safety (removals,
fixed settings, a folder in the way), `3` failed while running, `64` bad command line.

## Installing and running the tool

**`architect-luna: command not found`** (macOS/Linux) or **`'architect-luna' is not recognized`**
(Windows). The global tools folder isn't on your `PATH`. See
[getting started, step 2](getting-started.md#2-install-architect-luna) for the line to add, then
open a new terminal. `dotnet tool list --global` shows whether the tool is installed at all.

**`Tool 'architect-luna' is already installed.`** You're installing over an existing copy.
Uninstall first: `dotnet tool uninstall --global architect-luna`, then install again.

**The tool behaves like an older version after a `git pull`.** The installed copy doesn't follow
the repository. Re-pack and reinstall (uninstall then install), or run it from source with
`dotnet run --project src/ArchitectLuna.Cli -- <arguments>`.

**`Targeting net11.0 needs the .NET 11 SDK or newer, but the newest installed SDK is .NET 10.
Install the .NET 11 SDK, or pick a framework you have with --framework (net10.0).`** (exit code 3)
The spec asks for `framework: net11.0`. Install the .NET 11 SDK or use `net10.0`.

## The spec file

**`Spec file 'missing.yaml' was not found.`** The path is relative to the folder you're in.
Check with `ls`, or pass the full path.

**`<file> is not valid (N problem(s)):`** (from `validate`) or **`<file> has errors:`** (from
`apply`), followed by a list. Each line starts with where the problem is: `file:line:column`, then
a path into the file. `typo.yaml:14:13: features[0].entities[1].fields[2]` means the third field
of the second entity of the first feature, on line 14. A misspelt key gets `Did you mean ...?`.
`architect-luna validate <spec>` shows the same list without touching anything. The common ones:

| Message | Cause | Fix |
|---|---|---|
| `unknown key 'adaptor'. Allowed keys: solution, adapter, … Did you mean 'adapter'?` | a typo, or a key in the wrong place | use one of the listed keys, at the right indentation |
| `unknown value 'postgres'. Valid values: none, in-memory, efcore-postgres, efcore-sqlserver, marten.` | value not in the list | use a listed value exactly |
| `expected 'Name: Type' or 'Name:Type', got 'Total decimal'.` | missing colon in a field | `- Total: decimal` |
| `'type' is required.` | a long-form field (with `name:`) has no `type:` | add `type: …` |
| `'my-shop' is not a valid C# name (letters, digits and '_', not starting with a digit).` | a name with `-`, `.`, spaces or a leading digit | `MyShop` |
| `the type of field 'X' must be a plain value, e.g. 'X: string'.` | something other than a plain type after `X:` | write the type as text: `X: string?` |
| `expected a list (items starting with '-').` | `features`, `entities`, `fields`, … isn't a list | start each item with `- ` |
| `expected a mapping (key: value pairs).` | e.g. `database: on-startup` | `database:` then `applyMode: on-startup` on the next line, indented |
| `yamlerr.yaml:4:3: line 4: not valid YAML: While parsing a block collection, did not find expected '-' indicator.` | indentation is off near that line | line up items in a list under each other; use spaces, not tabs |

**`spec.adapter (line 2): The 'mediatr' adapter was replaced by 'mediator' …`** MediatR was the
old default; it needs a paid licence for commercial use from version 13. Use `adapter: mediator`.
The message goes on to explain how to move an existing MediatR project over.

**A rule with a comma builds into broken code**, e.g. `rules: [InclusiveBetween(1, 10)]`
gives a compile error in a `...Validator.cs` file. Inside `[ ]` the comma splits the item in two.
Quote it: `rules: ["InclusiveBetween(1, 10)"]`, or use one rule per line.

**A regular expression rule gives `error CS1009: Unrecognized escape sequence`.** The rule is
copied into C# as written, and a backslash inside a normal C# string starts an escape. Make it a
verbatim C# string with `@`, inside single YAML quotes:
`rules: ['Matches(@"^\+?[0-9 ]{7,15}$")']`.

**A rule from an older FluentValidation example doesn't exist**, e.g. `ScalePrecision` gives
`does not contain a definition for 'ScalePrecision'`. Generated solutions use FluentValidation
12, where it is `PrecisionScale(precision, scale, ignoreTrailingZeros)`:
`"PrecisionScale(10, 2, false)"`.

**A rule with a typo** (`GreaterThen(0)`) isn't caught by the tool; the build fails in the
generated validator with `'IRuleBuilderInitial<...>' does not contain a definition for
'GreaterThen'`. Fix the rule in the spec and apply again.

## The model the spec describes

**Model problems** come in the same list, after the file's own problems.

| Message | Fix |
|---|---|
| `features[0].entities[0]: entity 'Orders.Order': Entity 'Order' already exists in feature 'Orders'.` | two entities with one name in a feature; rename one |
| `duplicate feature name 'Orders'.` | merge the two features or rename one |
| `route clash: Orders.A (POST /api/v1/x) and Orders.B (POST /api/v1/x) map to the same HTTP route. Rename one, move it to another feature, or give it an explicit route.` | change one `route`, or move one operation to another feature |

## Applying to an existing solution

**`'/path/Shop' already exists but isn't an ArchitectLuna solution (no .architect/model.yaml).
Pick another --output folder or remove it.`** (exit code 2) The target folder exists and wasn't made by this
tool. Use `-o` to put the solution elsewhere, or rename the folder that's in the way.

**`The spec changes settings that are fixed once a solution is scaffolded (changing them needs a
new solution):`** (exit code 2)

```
  - spec.adapter: adapter: the solution has 'mediator', the spec says 'wolverine'
  - spec.framework: framework: the solution has 'net10.0', the spec says 'net11.0'
```

Put the old values back in the spec. To really switch, see
[known limits](known-limits.md#switching-adapter-persistence-or-layout).

**`The spec removes these, which deletes their generated code. Nothing was changed. If you
go ahead, files with hand-edited code are copied to .architect/removed/ first:`**
(exit code 2) The spec no longer lists something the solution has. Each line says what would go and what
happens to its data. If that's intended, run again with
`--allow-removals`; edited files are backed up to `.architect/removed/` first. If not, put it
back in the spec. A renamed item shows up as a removal plus an addition.

**`Warning: these hand-edited regions were kept, but the generator's own code for them has
changed since you edited them (for example a new field that your custom code doesn't handle
yet). Review and merge by hand:`** followed by files. Not an error: your code inside the named region was kept,
but the tool's version of that region changed (usually because a field was added). Open each
file and update your code, e.g. to set the new field.

**`Overwrote hand edits outside protected regions in 2 file(s). A copy of each was kept:`** Somebody
changed generated code outside the region markers, and `apply` wrote it again. Your version is in
`.architect/overwritten/<same path>`: move what you need into a region, the spec or a file of your own,
then delete the copy. `plan` lists these files beforehand as `edits will be lost`. A solution made with an
older version starts being checked after its next `apply`.

## The installed tool is older than the docs

**`Unknown command 'plan'`** (or `validate`, `apply`), or a tool that doesn't know `--version`. Update the CLI
and the MCP server together; they share one version:

```bash
dotnet tool update --global architect-luna
dotnet tool update --global architect-luna-mcp
architect-luna --version && architect-luna-mcp --version   # the same number twice
```

## Commands outside a solution

**`Could not find .architect/model.yaml in this directory or any parent. Run this command from
inside a solution created with 'architect-luna new api'.`** `generate`, `add …`, `sync`,
`config set` and `spec export` work on the solution you're in. `cd` into it (any folder inside
it works).

## Building and running the generated solution

**`dotnet format` warnings during `apply`.** Formatting is best effort and capped at three
minutes; a warning doesn't fail the run. Use `--no-format` to skip it.

**`NU1903: Package 'YamlDotNet' … has a known high severity vulnerability`** while building
*this repository* (not a generated solution). Known; it's a warning only.

**A request returns 500 and the log mentions a missing table or `relation "..." does not
exist`, or the API stops with `The database is out of date`.** The tables are missing or older than
the code. Run `dotnet run --project src/<Solution>.Migrations`. A solution without that project (made by
an earlier version) needs an EF Core migration, or `applyMode: on-startup` for a new database:
[workflows](workflows.md#databases-and-migrations).

**The API stops at startup with `No database connection string`.** The API isn't running in
Development, where `appsettings.Development.json` has one. Set `ConnectionStrings__Default`.

**After changing an entity's behaviours, or upgrading an older solution, saving fails with `column "CorrelationId"
does not exist`.** The table is older than the entity. Add a migration, or drop and recreate a development database.

**A database client gets `password authentication failed for user "postgres"`.** The AppHost and
`docker compose` both publish their own database on the same port, and the AppHost's wins while both run.
Both use the password in `appsettings.Development.json`, but a database keeps the password it was first created
with. For one created by an older version, stop the AppHost, remove its volume (`docker volume ls`, then
`docker volume rm <solution>.apphost-...-postgres-data`; this deletes its data) and start it again.

**"Address already in use" when starting a solution.** A solution's ports come from its name, so two
solutions rarely share one, but one created by an older version always uses 5432, 5080 and 5443. Change the
port in `AppHost.cs`, `docker-compose.yml`, `launchSettings.json` and `appsettings.Development.json`.

**A request returns 500 with `Failed to connect to 127.0.0.1:<port>`** (or SQL Server's
equivalent). The database isn't running. `docker compose up -d` in the solution folder starts
the one the solution expects, or point `ConnectionStrings__Default` at yours. `/health/ready`
reports this too.

**A bespoke command or query returns 500 (`"title":"An unexpected error occurred."`), and the
log shows `NotImplementedException`.** Expected: bespoke handlers (and every handler with
`persistence: none`) are placeholders. Write the logic inside
the handler's `// <architect:region name="handler-body">` block.

**A request with a date and time fails with a 500, and the log says `Cannot write
DateTimeOffset with Offset=02:00:00 to PostgreSQL type 'timestamp with time zone', only offset 0
(UTC) is supported`** (or the same for a `DateTime` with `Kind=Unspecified`). Npgsql stores only
UTC instants. Send UTC values from the client (`2027-01-05T07:00:00Z`), or convert in the handler
region with `.ToUniversalTime()`.

**A broken unique, foreign key, check or exclusion constraint returns 500 (`"title":"A database error
occurred."`) instead of 409.** The solution was created by an older version, and `ProblemDetailsExceptionHandler.cs`
(in the Api project's `Common` folder) is written only once. Add `using System.Data.Common;`, this case above
`_ => new ProblemDetails`:

```csharp
_ when IsConstraintViolation(exception) => new ProblemDetails
{
    Status = StatusCodes.Status409Conflict,
    Title = "The request conflicts with the current state of the resource.",
    Detail = "It breaks a rule about data that is already stored, such as a value that must be unique.",
    Extensions = { ["code"] = "conflict" },
},
```

and this method:

```csharp
private static bool IsConstraintViolation(Exception exception)
{
    for (Exception? current = exception; current is not null; current = current.InnerException)
    {
        if (current is DbException database
            && (database.SqlState is "23001" or "23503" or "23505" or "23514" or "23P01"
                || database.GetType().GetProperty("Number")?.GetValue(database) is 547 or 2601 or 2627))
        {
            return true;
        }
    }

    return false;
}
```

**A Marten solution stops at startup with `3D000: database "ledger" does not exist`.** Marten
creates its tables but not the database itself. `docker compose up` creates it for you (the
`POSTGRES_DB` setting); with your own PostgreSQL run `createdb ledger` (or `CREATE DATABASE`) first.
The EF Core Migrations project creates the database itself.

**`docker compose up` fails with `Cannot connect to the Docker daemon`.** Docker Desktop (or the
Docker service) isn't running. Start it and try again.
