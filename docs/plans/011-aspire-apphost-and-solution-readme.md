# 011: .NET Aspire AppHost and a runnable README in every generated solution

> **Changed since (plan 013):** there is no ServiceDefaults project any more. Its telemetry, resilience and
> health checks are extension methods in the API (`Common/TelemetryExtensions.cs`), and Aspire generates the
> database password instead of reading one from `appsettings.json`.

**Size:** L (spans the whole adapter × persistence × layout matrix). **Status:** Done.
**Asked for by:** Martin, 2026-12-22: "the aspire app host project should be included in every item
as a .AppHost that spins up the project nicely ... It should bring up the db and everything needed
for the project to run", and "a read me ... I want to be able to quick overview a read me to be
able to run the project".

## Goal

`dotnet run --project src/<Solution>.AppHost` in any generated solution starts the API, the database
its persistence option needs and the Aspire dashboard, with no manual setup beyond Docker. The
solution's root `README.md` gives a one-screen overview: projects and what each is for,
prerequisites, how to run it, where Swagger and the dashboard are, how to re-apply the spec, and
where hand-written code goes.

## Design

- **Two new projects, written once at scaffold time** (`Cli/Scaffolding/AspireFiles.cs`, pure: it
  returns `GeneratedFile`s), registered in the solution:
  - `src/<Solution>.AppHost`: `Microsoft.NET.Sdk` + `Aspire.Hosting.AppHost`, matching the Aspire 17
    `aspire-apphost` template. The Api is added with `AddDotnetProject("api", "../<Solution>.Api/...csproj")`
    (Aspire.Hosting.Dotnet; Aspire 17 obsoletes `AddProject<TProject>`), so the AppHost needs no
    project reference.
  - `src/<Solution>.ServiceDefaults`: the template's ServiceDefaults (OpenTelemetry, service
    discovery, HTTP resilience, a `live` check). One change: `MapDefaultEndpoints` maps only
    `/alive`, because the Api already maps `/health` and `/health/ready`.
- **Database per persistence option.** `efcore-postgres`/`marten` → `AddPostgres`, `efcore-sqlserver`
  → `AddSqlServer`, `in-memory`/`none` → no container. The Api gets the database with
  `WithReference(database, "Default")`, i.e. `ConnectionStrings__Default`, the name every provider's
  `AddPersistence` already reads, so no persistence template changed. `WaitFor(database)` and
  `WithHttpHealthCheck("/health/ready")` make the dashboard show the API healthy only once it can
  reach the database. `WithDataVolume()` keeps data between runs.
- **Same database for every way of running.** The container is published on the port that
  `docker-compose.yml` and `appsettings.Development.json` already use (5432 / 1433), with the
  development password kept as an Aspire parameter in the AppHost's `appsettings.json`
  (`Parameters:postgres-password` / `sqlserver-password`). So `dotnet ef` (design-time factory),
  a plain `dotnet run` of the Api and the generated Api test all reach the AppHost's database.
  The connection string itself still comes from Aspire. Trade-off: the port must be free; the
  README says so and where to change it.
- **Program.cs** gains `builder.AddServiceDefaults();` and `app.MapDefaultEndpoints();`
  (`ProgramCsBuilder`); the Api project references ServiceDefaults in both layouts.
- **Launch settings:** the `http` profile first (with `ASPIRE_ALLOW_UNSECURED_TRANSPORT`) so
  `dotnet run` works without a trusted dev certificate; `https` as the second profile. Dashboard
  ports and the AppHost `UserSecretsId` are derived from the solution name, so output is
  deterministic and each solution keeps its own generated secrets.
- **Packages** are pinned in `TargetFrameworks` like every other package (Aspire 17.0.2,
  OpenTelemetry 1.22.0, resilience/service discovery 10.11.1 on net10.0 and 11.1.0 on net11.0). The
  AppHost also references YamlDotNet 18.1.2 and, for SQL Server, Microsoft.Bcl.Cryptography 10.0.16
  to lift transitive versions with high-severity advisories (NU1903).
- **README** moved to `Cli/Scaffolding/SolutionReadme.cs` and rewritten: quick start (AppHost)
  first, then a project table per layout, prerequisites, other ways to run, build and test,
  re-applying the spec (`validate`/`plan`/`apply`, `spec export`), where hand-written code goes,
  and database notes (apply mode, EF migration commands for the project that holds the DbContext,
  Marten). `docs/local-development.md` and the generated `AGENTS.md` mention the AppHost too.

## Fixes found while proving it

- SQL Server's local connection string used `Trusted_Connection=True` (Windows only) in
  `appsettings.Development.json` and the EF design-time factory; both now use `sa` on
  `localhost,1433` with the same password as `docker-compose.yml` and the AppHost.
- Clean Architecture + EF Core: the Api project resolved an older `Microsoft.EntityFrameworkCore.Relational`
  than Infrastructure was compiled against (Design is `PrivateAssets=all`), so `on-startup` apply
  mode crashed with `FileNotFoundException` (MSB3277 at build). The EF providers now reference
  Relational explicitly at the EF Core version.

## Tests

- `Template.Tests/Scaffolding/AspireAppHostTests.cs`: every adapter × persistence × layout × API style
  × framework combination gets the AppHost, ServiceDefaults, the Program.cs calls and a README that
  starts with the AppHost; database providers start their database and hand over `Default`;
  providers without a database run only the API; ports/passwords match compose and
  `appsettings.Development.json`; every package is pinned.
- `Template.Tests/ReadMeContentTests.cs`: README sections per layout and provider.
- E2E: `SpecApplyTests` checks a scaffolded solution contains both projects and the README, and the
  existing build tests now build the AppHost and ServiceDefaults too.

## Outcome

Shipped as designed. Proven by hand on 2026-12-22 (Linux, Docker 29, .NET SDK 10.0.116): generated
`samples/billing.yaml` (in-memory, Clean Architecture), an `efcore-postgres` Clean Architecture
spec (`on-startup`), a `marten` vertical-slice controllers spec and an `efcore-sqlserver` spec; each
built with 0 warnings, and `dotnet run --project src/<Solution>.AppHost` started the database
container (none for in-memory), the dashboard and the API, which answered `/health/ready`, a POST
and a paged GET through it. The API's `ConnectionStrings__Default` came from Aspire. A second run
reused the volume and the stored data. Existing solutions are not changed: the AppHost, ServiceDefaults,
Program.cs and README are scaffold-time files, so a solution created before this change keeps its
old shape (add the two projects by hand, or re-create it from its spec).
