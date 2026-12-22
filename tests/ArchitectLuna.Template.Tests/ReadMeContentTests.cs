using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// The README.md at the root of every generated solution (docs/plans/011-aspire-apphost-and-solution-readme.md):
/// a quick overview of the projects, prerequisites, how to run it (AppHost first), where Swagger and
/// the dashboard are, how to re-apply the spec and where hand-written code goes, plus the database
/// apply mode and provider-specific notes (docs/requirements/003-improvements.md §13).
/// </summary>
public sealed class ReadMeContentTests
{
    private static string ReadMe(string persistence, SolutionLayout layout = SolutionLayout.CleanArchitecture, DatabaseApplyMode applyMode = DatabaseApplyMode.Manual, ApiStyle apiStyle = ApiStyle.MinimalApi) =>
        SolutionReadme.Build(new SolutionReadme.Settings("BillingService", "mediator", persistence, layout, apiStyle, applyMode, "net10.0", "BillingService.slnx"));

    [Fact]
    public void ReadMe_OpensWithTheAppHostQuickStart()
    {
        var readme = ReadMe("in-memory");

        var quickStart = readme.IndexOf("## Quick start", StringComparison.Ordinal);
        Assert.True(quickStart > 0);
        Assert.True(readme.IndexOf("dotnet run --project src/BillingService.AppHost", StringComparison.Ordinal) > quickStart);
        Assert.True(quickStart < readme.IndexOf("## Projects", StringComparison.Ordinal), "the quick start comes before everything else");
        Assert.Contains($"http://localhost:{LocalPorts.For("BillingService").ApiHttp}/swagger", readme);
        Assert.Contains($"http://localhost:{AspireFiles.DashboardPorts("BillingService").Http}", readme);
        Assert.Contains("dotnet run --project src/BillingService.Api", readme);
        Assert.Contains("docker compose up --build", readme);
    }

    [Fact]
    public void ReadMe_CleanArchitecture_ListsEveryProjectWithItsPurpose()
    {
        var readme = ReadMe("in-memory");

        foreach (var project in new[]
        {
            "src/BillingService.AppHost", "src/BillingService.Api",
            "src/BillingService.Application", "src/BillingService.Domain", "src/BillingService.Infrastructure",
            "tests/BillingService.Api.Tests", "tests/BillingService.Application.Tests", "tests/BillingService.Infrastructure.Tests",
        })
        {
            Assert.Contains($"| `{project}` |", readme);
        }
    }

    [Fact]
    public void ReadMe_VerticalSlice_ListsOnlyItsProjects()
    {
        var readme = ReadMe("in-memory", SolutionLayout.VerticalSlice);

        Assert.Contains("| `src/BillingService.Api` |", readme);
        Assert.Contains("| `src/BillingService.AppHost` |", readme);
        Assert.Contains("| `tests/BillingService.Api.Tests` |", readme);
        Assert.DoesNotContain("BillingService.Domain", readme);
        Assert.Contains("src/BillingService.Api/Features/<Feature>/<Operation>/", readme);
    }

    [Fact]
    public void ReadMe_ExplainsReapplyingTheSpecAndWhereHandWrittenCodeGoes()
    {
        var readme = ReadMe("in-memory", applyMode: DatabaseApplyMode.OnStartup);

        Assert.Contains("architect-luna apply architect.yaml", readme);
        Assert.Contains("architect-luna spec export", readme);
        Assert.Contains("architect:region", readme);
        Assert.Contains("src/BillingService.Application/Features/<Feature>/<Operation>/", readme);
        Assert.Contains("database apply mode `on-startup`", readme);
    }

    [Theory]
    [InlineData("efcore-postgres", "PostgreSQL")]
    [InlineData("marten", "PostgreSQL")]
    [InlineData("efcore-sqlserver", "SQL Server")]
    public void ReadMe_DatabaseSolution_SaysDockerIsNeededAndWhichPort(string persistence, string engine)
    {
        var readme = ReadMe(persistence);

        Assert.Contains($"starts {engine} in a Docker container", readme);
        Assert.Contains("Docker (Docker Desktop", readme);
        Assert.Contains($"localhost:{LocalPorts.For("BillingService").Database}", readme);
        Assert.Contains("docker compose up -d db", readme);
    }

    [Theory]
    [InlineData("in-memory")]
    [InlineData("none")]
    public void ReadMe_NoDatabaseSolution_NeedsNoDocker(string persistence)
    {
        var readme = ReadMe(persistence);

        Assert.Contains("Nothing else is needed", readme);
        Assert.DoesNotContain("docker compose up -d db", readme);
    }

    [Theory]
    [InlineData(SolutionLayout.CleanArchitecture)]
    [InlineData(SolutionLayout.VerticalSlice)]
    public void ReadMe_EfCoreSolution_SaysHowToAddAndRunAMigration(SolutionLayout layout)
    {
        var readme = ReadMe("efcore-postgres", layout);

        Assert.Contains("dotnet ef migrations add AddMyIndex --project src/BillingService.Migrations", readme);
        Assert.Contains("dotnet run --project src/BillingService.Migrations", readme);
        Assert.DoesNotContain("grate", readme);
    }

    [Fact]
    public void ReadMe_MartenSolution_SaysWhereSqlFilesGo_NotEfCommands()
    {
        var readme = ReadMe("marten");

        Assert.Contains("src/BillingService.Migrations/Scripts", readme);
        Assert.Contains("grate", readme);
        Assert.DoesNotContain("dotnet ef migrations add", readme);
    }

    [Fact]
    public void ReadMe_InMemorySolution_HasNeitherEfNorMartenSection()
    {
        var readme = ReadMe("in-memory");

        Assert.DoesNotContain("dotnet ef migrations add", readme);
        Assert.DoesNotContain("BillingService.Migrations", readme);
    }
}
