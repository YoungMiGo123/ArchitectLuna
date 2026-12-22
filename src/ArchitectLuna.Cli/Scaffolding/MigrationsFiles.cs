using System.Text;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// The runnable <c>src/{Solution}.Migrations</c> project of every solution with a database
/// (docs/plans/015-migrations-project-and-rental-gaps.md): the only thing that changes the schema. The AppHost and
/// Compose run it before the Api; a pipeline runs it before a deploy. EF Core solutions keep their
/// migrations in it. Marten solutions get Marten's own tables, then the SQL files in Scripts, run by
/// grate. It also creates Wolverine's message tables. Written once at scaffold time, like the
/// AppHost, so the team can add to it (seed data, for example).
/// </summary>
public static class MigrationsFiles
{
    public static string ProjectName(string solutionName) => $"{solutionName}.Migrations";

    public static string ProjectRoot(string solutionName) => $"src/{ProjectName(solutionName)}";

    public static string Csproj(string solutionName) => $"{ProjectRoot(solutionName)}/{ProjectName(solutionName)}.csproj";

    public static bool IsEfCore(PersistenceProvider provider) =>
        provider is PersistenceProvider.EfCorePostgres or PersistenceProvider.EfCoreSqlServer;

    public static IReadOnlyList<string> Packages(PersistenceProvider provider) => IsEfCore(provider)
        ? new[] { "Microsoft.EntityFrameworkCore.Design", "Microsoft.EntityFrameworkCore.Relational", "Microsoft.Extensions.Hosting" }
        : new[] { "grate.postgresql", "Microsoft.Extensions.Hosting" };

    public static IReadOnlyList<GeneratedFile> BuildAll(GenerationContext context, PersistenceProvider provider, string targetFramework = TargetFrameworks.Default)
    {
        var name = context.RootNamespace;
        var root = ProjectRoot(name);
        var files = new List<GeneratedFile>
        {
            new(Csproj(name), Project(context, provider, targetFramework)),
            new($"{root}/Program.cs", IsEfCore(provider) ? EfCoreProgram(context, provider) : MartenProgram(context)),
            new($"{root}/Properties/launchSettings.json", LaunchSettings(name)),
        };
        if (IsEfCore(provider))
        {
            files.Add(new($"{root}/{name}DbContextFactory.cs", EfCoreFactory(context, provider)));
            files.Add(new(".config/dotnet-tools.json", ToolManifest(targetFramework)));
        }
        else
        {
            files.Add(new($"{root}/Scripts/README.md", ScriptsReadme(name)));
        }

        return files;
    }

    private static string Project(GenerationContext context, PersistenceProvider provider, string targetFramework)
    {
        var name = context.RootNamespace;
        var reference = $"{name}.{(context.HasSeparateInfrastructure ? "Infrastructure" : "Api")}";
        var scripts = IsEfCore(provider)
            ? string.Empty
            : "\n    <None Update=\"Scripts/**/*.sql\" CopyToOutputDirectory=\"PreserveNewest\" />";
        var project = $$"""
        <Project Sdk="Microsoft.NET.Sdk">

          <PropertyGroup>
            <OutputType>Exe</OutputType>
          </PropertyGroup>

          <ItemGroup>
            <ProjectReference Include="../{{reference}}/{{reference}}.csproj" />
          </ItemGroup>

          <ItemGroup>
            <!-- The Api's development connection string, so there is only one to change. -->
            <Content Include="../{{name}}.Api/appsettings.Development.json" Link="appsettings.Development.json" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="Never" />{{scripts}}
          </ItemGroup>

        </Project>
        """;
        return ProjectFiles.WithPackageReferences(project, Packages(provider), targetFramework);
    }

    private const string ConnectionString =
        """
        var connectionString = builder.Configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("No database connection string: set the ConnectionStrings__Default environment variable.");
        """;

    private static string EfCoreProgram(GenerationContext context, PersistenceProvider provider)
    {
        var name = context.RootNamespace;
        var usings = new List<string> { $"{name}.Migrations", "Microsoft.EntityFrameworkCore", "Microsoft.Extensions.Configuration", "Microsoft.Extensions.Hosting" };
        var messageTables = string.Empty;
        if (context.MessagingIntegration)
        {
            usings.AddRange(new[] { "Microsoft.Extensions.DependencyInjection", "Wolverine", "Wolverine.Persistence.Durability", provider == PersistenceProvider.EfCorePostgres ? "Wolverine.Postgresql" : "Wolverine.SqlServer" });
            messageTables = $$"""


            // Wolverine's message tables, in the "wolverine" schema.
            builder.UseWolverine(options =>
            {
                options.Discovery.DisableConventionalDiscovery();
                options.PersistMessagesWith{{(provider == PersistenceProvider.EfCorePostgres ? "Postgresql" : "SqlServer")}}(connectionString, "wolverine");
            });
            using var host = builder.Build();
            await host.Services.GetRequiredService<IMessageStore>().Admin.MigrateAsync();
            """;
        }

        return $$"""
        {{Usings(usings)}}

        // Brings the database up to date, then exits:
        //   dotnet run --project {{ProjectRoot(name)}}
        // The Api never changes the schema. Run this before it: the AppHost and docker compose do so for you;
        // in a pipeline, run it (or the image's "migrations" target) before the deploy.
        // `architect-luna apply` adds a migration when an entity changes. After changing the mapping by hand:
        //   dotnet ef migrations add <Name> --project {{ProjectRoot(name)}}
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
        {{ConnectionString}}

        await using var dbContext = {{name}}DbContextFactory.Create(connectionString);
        if (!dbContext.Database.GetMigrations().Any() && dbContext.Model.GetEntityTypes().Any())
        {
            throw new InvalidOperationException("There are entities but no migrations. Add the first one: dotnet ef migrations add Initial --project {{ProjectRoot(name)}}");
        }

        await dbContext.Database.MigrateAsync();{{messageTables}}

        Console.WriteLine("The database is up to date.");
        """;
    }

    private static string EfCoreFactory(GenerationContext context, PersistenceProvider provider)
    {
        var name = context.RootNamespace;
        var use = provider == PersistenceProvider.EfCorePostgres ? "UseNpgsql" : "UseSqlServer";
        return $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Design;
        using {{context.Infrastructure.RootNamespace}};

        namespace {{name}}.Migrations;

        /// <summary>
        /// Creates the DbContext for this program and for `dotnet ef`, with the migrations in this project.
        /// Adding a migration needs no database; `dotnet ef database update` reads ConnectionStrings__Default.
        /// </summary>
        public sealed class {{name}}DbContextFactory : IDesignTimeDbContextFactory<{{name}}DbContext>
        {
            public {{name}}DbContext CreateDbContext(string[] args) =>
                Create(Environment.GetEnvironmentVariable("ConnectionStrings__Default"));

            public static {{name}}DbContext Create(string? connectionString)
            {
                var options = new DbContextOptionsBuilder<{{name}}DbContext>()
                    .{{use}}(connectionString, database => database
                        .MigrationsAssembly(typeof({{name}}DbContextFactory).Assembly)
                        .EnableRetryOnFailure())
                    .Options;
                return new {{name}}DbContext(options, userContext: null!, clock: null!); // migrations never save entities
            }
        }
        """;
    }

    private static string MartenProgram(GenerationContext context)
    {
        var name = context.RootNamespace;
        var usings = new List<string>
        {
            context.Infrastructure.RootNamespace, "grate.DependencyInjection", "grate.Migration", "grate.postgresql.DependencyInjection", "JasperFx", "Marten",
            "Microsoft.Extensions.Configuration", "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting", "Microsoft.Extensions.Logging", "Npgsql",
        };
        var addWolverine = string.Empty;
        var messageTables = string.Empty;
        if (context.MessagingIntegration)
        {
            usings.AddRange(new[] { "Wolverine", "Wolverine.Persistence.Durability" });
            addWolverine = "\nbuilder.UseWolverine(options => options.Discovery.DisableConventionalDiscovery());";
            messageTables = """


            // Wolverine's message tables, in the "wolverine" schema.
            await host.Services.GetRequiredService<IMessageStore>().Admin.MigrateAsync();
            """;
        }

        return $$"""
        {{Usings(usings)}}

        // Brings the database up to date, then exits:
        //   dotnet run --project {{ProjectRoot(name)}}
        // The Api never changes the schema. Run this before it: the AppHost and docker compose do so for you;
        // in a pipeline, run it (or the image's "migrations" target) before the deploy.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
        {{ConnectionString}}

        // Only the document store is used here, not the request services registered along with it.
        builder.ConfigureContainer(new DefaultServiceProviderFactory());
        builder.Services.AddPersistence(builder.Configuration);{{addWolverine}}

        // Marten removes indexes it doesn't know from its tables, so tell it about the ones from Scripts.
        var ownIndexes = await OwnIndexesAsync(connectionString);
        builder.Services.ConfigureMarten(options =>
        {
            options.AutoCreateSchemaObjects = AutoCreate.CreateOrUpdate; // the Api has None
            options.Policies.ForAllDocuments(document =>
            {
                foreach (var index in ownIndexes)
                {
                    document.IgnoreIndex(index);
                }
            });
        });

        builder.Logging.AddFilter("Grate.Migration", LogLevel.Warning).AddFilter("grate.Migration.DbMigrator", LogLevel.Information);
        builder.Services.AddGrate(grate => grate
            .WithConnectionString(connectionString)
            .WithSqlFilesDirectory(Path.Combine(AppContext.BaseDirectory, "Scripts"))
            .WithOutputFolder(Path.Combine(Path.GetTempPath(), "grate"))).UsePostgreSQL();
        using var host = builder.Build();

        // 1. The document tables.
        await host.Services.GetRequiredService<IDocumentStore>().Storage.ApplyAllConfiguredChangesToDatabaseAsync(AutoCreate.CreateOrUpdate);{{messageTables}}

        // 2. The SQL files in Scripts (see its README).
        await host.Services.GetRequiredService<IGrateMigrator>().Migrate();

        Console.WriteLine("The database is up to date.");

        static async Task<IReadOnlyList<string>> OwnIndexesAsync(string connectionString)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                @"select indexname from pg_indexes where tablename like 'mt\_doc\_%' and indexname not like 'mt\_doc\_%' and indexname not like 'pkey\_mt\_%'",
                connection);
            await using var reader = await command.ExecuteReaderAsync();
            var names = new List<string>();
            while (await reader.ReadAsync())
            {
                names.Add(reader.GetString(0));
            }

            return names;
        }
        """;
    }

    private static string Usings(IEnumerable<string> usings) => string.Join("\n", usings.Distinct().Select(u => $"using {u};"));

    /// <summary>Only the environment: a connection string here would win over the one a pipeline sets.</summary>
    private static string LaunchSettings(string solutionName) =>
        $$"""
        {
          "$schema": "https://json.schemastore.org/launchsettings.json",
          "profiles": {
            "{{ProjectName(solutionName)}}": {
              "commandName": "Project",
              "environmentVariables": {
                "DOTNET_ENVIRONMENT": "Development"
              }
            }
          }
        }
        """;

    /// <summary>Pins `dotnet ef` to the solution's EF Core version, so nobody depends on a global install.</summary>
    private static string ToolManifest(string targetFramework) =>
        $$"""
        {
          "version": 1,
          "isRoot": true,
          "tools": {
            "dotnet-ef": {
              "version": "{{TargetFrameworks.PackageVersion(targetFramework, "dotnet-ef")}}",
              "commands": [
                "dotnet-ef"
              ]
            }
          }
        }
        """;

    private static string ScriptsReadme(string solutionName) =>
        $$"""
        # SQL scripts

        `dotnet run --project {{ProjectRoot(solutionName)}}` creates and updates Marten's own tables, then runs the
        `.sql` files here with [grate](https://grate-devs.github.io/grate/), in name order within each folder:

        | Folder | Runs | For |
        |---|---|---|
        | `up` | once per database | tables, indexes, constraints, data changes: `001_add_audit_note.sql` |
        | `functions`, `views`, `sprocs`, `indexes` | when the file is new or changed | anything written as `create or replace` / `if not exists` |
        | `permissions`, `afterMigration` | every time | grants, checks |

        Create only the folders you need. Don't edit an `up` script that has already run: add a new one.

        Marten owns its `mt_doc_*` tables. Indexes, triggers and check constraints added to them here are kept, as long
        as an index name doesn't start with `mt_doc_`. **Don't add columns to them:** Marten drops columns it doesn't
        know, with their data. Use a table of your own, or add the field to the spec.
        """;
}
