using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>docs/plans/015: a new solution's Migrations project is the only thing that changes its schema.</summary>
public sealed class MigrationsProjectTests
{
    private const string Root = "src/BillingService.Migrations";

    private static GenerationContext Context(bool clean, bool messaging = false) =>
        (clean ? GenerationTestHarness.CleanArchitectureContext() : GenerationTestHarness.VerticalSliceContext()) with
        {
            MigrationsProjectRoot = Root,
            MessagingIntegration = messaging,
        };

    private static string File(IReadOnlyList<GeneratedFile> files, string path) => GenerationTestHarness.ContentOf(files, path);

    [Theory]
    [InlineData(PersistenceProvider.EfCorePostgres, true, "BillingService.Infrastructure", "UseNpgsql")]
    [InlineData(PersistenceProvider.EfCoreSqlServer, false, "BillingService.Api", "UseSqlServer")]
    public void EfCore_KeepsItsMigrationsInARunnableProject(PersistenceProvider provider, bool clean, string reference, string use)
    {
        var files = MigrationsFiles.BuildAll(Context(clean), provider);

        var project = File(files, $"{Root}/BillingService.Migrations.csproj");
        Assert.Contains("<OutputType>Exe</OutputType>", project);
        Assert.Contains($"../{reference}/{reference}.csproj", project);
        Assert.DoesNotContain("grate", project); // the user's choice: EF migrations on their own
        var factory = File(files, $"{Root}/BillingServiceDbContextFactory.cs");
        Assert.Contains($".{use}(", factory);
        Assert.Contains(".MigrationsAssembly(typeof(BillingServiceDbContextFactory).Assembly)", factory);
        Assert.Contains("MigrateAsync()", File(files, $"{Root}/Program.cs"));
        Assert.Contains("\"dotnet-ef\"", File(files, ".config/dotnet-tools.json"));
    }

    [Fact]
    public void Marten_AppliesItsTables_ThenRunsSqlFilesWithGrate_AndKeepsTheirIndexes()
    {
        var files = MigrationsFiles.BuildAll(Context(clean: true), PersistenceProvider.Marten);

        var program = File(files, $"{Root}/Program.cs");
        Assert.True(program.IndexOf("ApplyAllConfiguredChangesToDatabaseAsync", StringComparison.Ordinal) < program.IndexOf("Migrate();", StringComparison.Ordinal));
        Assert.Contains("document.IgnoreIndex(index)", program); // Marten would drop them on the next run
        Assert.Contains("grate.postgresql", File(files, $"{Root}/BillingService.Migrations.csproj"));
        Assert.Contains("Scripts/**/*.sql", File(files, $"{Root}/BillingService.Migrations.csproj"));
    }

    [Theory]
    [InlineData(PersistenceProvider.EfCorePostgres)]
    [InlineData(PersistenceProvider.EfCoreSqlServer)]
    [InlineData(PersistenceProvider.Marten)]
    public void WolverinesTables_ComeFromTheMigrationsProject_NotTheApi(PersistenceProvider provider)
    {
        Assert.Contains("Admin.MigrateAsync()", File(MigrationsFiles.BuildAll(Context(true, messaging: true), provider), $"{Root}/Program.cs"));
        Assert.DoesNotContain("Wolverine", File(MigrationsFiles.BuildAll(Context(true), provider), $"{Root}/Program.cs"));
        Assert.Contains("AutoBuildMessageStorageOnStartup = AutoCreate.None", ProgramCsBuilder.BuildProgramCs(Context(true, messaging: true), "wolverine", provider));
    }

    [Theory]
    [InlineData("efcore-postgres", DatabaseApplyMode.OnStartup)]
    [InlineData("efcore-sqlserver", DatabaseApplyMode.Manual)]
    [InlineData("marten", DatabaseApplyMode.OnStartup)]
    [InlineData("marten", DatabaseApplyMode.Manual)]
    public void TheApi_OnlyChecksTheSchema_InEveryApplyMode(string persistence, DatabaseApplyMode mode)
    {
        var files = GenerationTestHarness.PersistenceSolutionFiles(Context(clean: true), persistence, GenerationTestHarness.InvoiceFeature(), mode);

        var registration = File(files, "src/BillingService.Infrastructure/PersistenceRegistration.cs");
        Assert.Contains("AddHostedService<DatabaseSchemaCheck>()", registration);
        Assert.DoesNotContain("ApplyAllDatabaseChangesOnStartup", registration);
        Assert.DoesNotContain("AutoCreate.All", registration);
        Assert.DoesNotContain(files, f => f.RelativePath.EndsWith("DatabaseInitializer.cs", StringComparison.Ordinal));
        Assert.Contains($"Run: dotnet run --project {Root}", File(files, "src/BillingService.Infrastructure/DatabaseSchemaCheck.cs"));
    }

    [Theory]
    [InlineData("efcore-postgres")]
    [InlineData("efcore-sqlserver")]
    public void ASolutionWithoutTheProject_StillMigratesAtStartup_ButRefusesAnOutdatedTable(string persistence)
    {
        var files = GenerationTestHarness.PersistenceSolutionFiles(GenerationTestHarness.CleanArchitectureContext(), persistence, GenerationTestHarness.InvoiceFeature());

        Assert.Contains("AddHostedService<DatabaseInitializer>()", File(files, "src/BillingService.Infrastructure/PersistenceRegistration.cs"));
        Assert.Contains("DatabaseSchemaCheck.EnsureUpToDateAsync(dbContext", File(files, "src/BillingService.Infrastructure/DatabaseInitializer.cs"));
    }

    [Theory]
    [InlineData(PersistenceProvider.EfCorePostgres)]
    [InlineData(PersistenceProvider.EfCoreSqlServer)]
    [InlineData(PersistenceProvider.Marten)]
    public void TheAppHostAndCompose_RunItBeforeTheApi(PersistenceProvider provider)
    {
        var appHost = AspireFiles.AppHostProgram("Billing", provider);
        Assert.Contains("builder.AddDotnetProject(\"migrations\", \"../Billing.Migrations/Billing.Migrations.csproj\")", appHost);
        Assert.Contains(".WaitForCompletion(migrations)", appHost);

        var compose = InfrastructureFiles.DockerCompose("Billing", provider);
        Assert.Contains("target: migrations", compose);
        Assert.Contains("condition: service_completed_successfully", compose);

        var dockerfile = InfrastructureFiles.Dockerfile("Billing", hasMigrations: true);
        Assert.Contains("AS migrations", dockerfile);
        // The last stage is what `docker build` makes by default, and that stays the API.
        Assert.True(dockerfile.IndexOf("AS migrations", StringComparison.Ordinal) < dockerfile.IndexOf("AS runtime", StringComparison.Ordinal));
    }

    [Fact]
    public void WithoutADatabase_NothingChanges()
    {
        Assert.DoesNotContain("migrations", AspireFiles.AppHostProgram("Billing", PersistenceProvider.InMemory));
        Assert.DoesNotContain("migrations", InfrastructureFiles.DockerCompose("Billing", PersistenceProvider.InMemory));
        Assert.DoesNotContain("migrations", InfrastructureFiles.Dockerfile("Billing"));
    }
}
