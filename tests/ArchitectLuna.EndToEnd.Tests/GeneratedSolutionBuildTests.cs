using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Full-pipeline regression coverage: for every adapter x persistence combination, actually
/// scaffold a solution, add a feature/entity, generate code, and run a real `dotnet build` over
/// the result. This is the only thing that would have caught (and now guards against regressing)
/// three real bugs that slipped past the fast unit-test suite: a Scriban double-paren validator
/// bug, an MSBuild satellite-resource culture-inference bug that silently dropped all embedded
/// templates, and a missing CancellationToken parameter on Wolverine handlers.
///
/// Slow and network-dependent (NuGet restores, several `dotnet` process launches, real MSBuild
/// compiles per case) — tagged with the "EndToEnd" Category trait so it can be run/filtered
/// separately from the fast ArchitectLuna.Core.Tests tier, e.g.:
///   dotnet test --filter Category=EndToEnd
///   dotnet test --filter Category!=EndToEnd
/// </summary>
public sealed class GeneratedSolutionBuildTests
{
    private const string SolutionName = "TestApi";
    private const string FeatureName = "Widgets";
    private const string EntityName = "Widget";

    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("mediator", "none")]
    [InlineData("mediator", "in-memory")]
    [InlineData("mediator", "efcore-postgres")]
    [InlineData("mediator", "efcore-sqlserver")]
    [InlineData("mediator", "marten")]
    [InlineData("wolverine", "none")]
    [InlineData("wolverine", "in-memory")]
    [InlineData("wolverine", "efcore-postgres")]
    [InlineData("wolverine", "efcore-sqlserver")]
    [InlineData("wolverine", "marten")]
    public void GeneratedSolution_Compiles_And_MatchesKnownGoodRegressions(string adapter, string persistence)
    {
        var cliDllPath = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var newApi = ProcessRunner.RunCli(cliDllPath, workDir, "new", "api", SolutionName, "--adapter", adapter, "--persistence", persistence, "--architecture", "vertical-slice");
            Assert.True(newApi.ExitCode == 0, $"'new api' (adapter={adapter}, persistence={persistence}) failed:\n{newApi}");

            var solutionRoot = Path.Combine(workDir, SolutionName);

            var addFeature = ProcessRunner.RunCli(cliDllPath, solutionRoot, "add", "feature", FeatureName);
            Assert.True(addFeature.ExitCode == 0, $"'add feature' failed:\n{addFeature}");

            var addEntity = ProcessRunner.RunCli(
                cliDllPath,
                solutionRoot,
                "add", "entity", FeatureName, EntityName,
                "--field", "Name:string",
                "--field", "Quantity:int",
                "--rule", "Quantity:GreaterThan(0)");
            Assert.True(addEntity.ExitCode == 0, $"'add entity' failed:\n{addEntity}");

            var generate = ProcessRunner.RunCli(cliDllPath, solutionRoot, "generate");
            Assert.True(generate.ExitCode == 0, $"'generate' failed:\n{generate}");

            AssertKnownGoodRegressions(solutionRoot);

            var build = ProcessRunner.RunDotnetBuild(solutionRoot, TimeSpan.FromMinutes(5));
            Assert.True(build.ExitCode == 0, $"'dotnet build' of the generated solution (adapter={adapter}, persistence={persistence}) failed:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void GeneratedSolution_WithControllersApiStyle_Compiles(string adapter)
    {
        // Persistence is already proven orthogonal to the envelope/api-style choice by the matrix
        // above and by the fast Template.Tests tier — in-memory persistence is enough here to
        // prove `--api-style controllers` compiles for real for both adapters, without redundantly
        // re-running the full persistence matrix under controllers too.
        var cliDllPath = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var newApi = ProcessRunner.RunCli(cliDllPath, workDir, "new", "api", SolutionName, "--adapter", adapter, "--persistence", "in-memory", "--architecture", "vertical-slice", "--api-style", "controllers");
            Assert.True(newApi.ExitCode == 0, $"'new api' (adapter={adapter}, api-style=controllers) failed:\n{newApi}");

            var solutionRoot = Path.Combine(workDir, SolutionName);

            var addFeature = ProcessRunner.RunCli(cliDllPath, solutionRoot, "add", "feature", FeatureName);
            Assert.True(addFeature.ExitCode == 0, $"'add feature' failed:\n{addFeature}");

            var addEntity = ProcessRunner.RunCli(
                cliDllPath,
                solutionRoot,
                "add", "entity", FeatureName, EntityName,
                "--field", "Name:string",
                "--field", "Quantity:int",
                "--rule", "Quantity:GreaterThan(0)");
            Assert.True(addEntity.ExitCode == 0, $"'add entity' failed:\n{addEntity}");

            var generate = ProcessRunner.RunCli(cliDllPath, solutionRoot, "generate");
            Assert.True(generate.ExitCode == 0, $"'generate' failed:\n{generate}");

            var apiProjectDir = Path.Combine(solutionRoot, "src", $"{SolutionName}.Api");
            var controllerPath = Path.Combine(apiProjectDir, "Features", FeatureName, $"{FeatureName}Controller.cs");
            Assert.True(File.Exists(controllerPath), $"Expected the feature's one generated controller at {controllerPath}");
            var controller = File.ReadAllText(controllerPath);
            Assert.Contains("[ApiController]", controller);
            Assert.Contains("[Route(\"api/v1/[controller]\")]", controller);
            Assert.Contains("public async Task<IActionResult> CreateWidget(", controller);
            Assert.Contains("public async Task<IActionResult> GetAllWidgets(", controller);

            var build = ProcessRunner.RunDotnetBuild(solutionRoot, TimeSpan.FromMinutes(5));
            Assert.True(build.ExitCode == 0, $"'dotnet build' of the generated solution (adapter={adapter}, api-style=controllers) failed:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    /// <summary>
    /// Content-level checks for specific known-good regressions, independent of whether the
    /// solution happens to compile (a subtle wording/route bug can compile fine and still be
    /// wrong at runtime).
    /// </summary>
    private static void AssertKnownGoodRegressions(string solutionRoot)
    {
        var apiProjectDir = Path.Combine(solutionRoot, "src", $"{SolutionName}.Api");
        var widgetsDir = Path.Combine(apiProjectDir, "Features", FeatureName);

        // Regression: a Scriban double-paren bug used to render validator rule lines as
        // ".GreaterThan(0)();" instead of ".GreaterThan(0);".
        foreach (var validatorFile in new[] { "CreateWidget/CreateWidgetValidator.cs", "UpdateWidget/UpdateWidgetValidator.cs" })
        {
            var path = Path.Combine(widgetsDir, validatorFile.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), $"Expected generated validator at {path}");

            var content = File.ReadAllText(path);
            Assert.Contains(".GreaterThan(0);", content);
            Assert.DoesNotContain(".GreaterThan(0)();", content);
        }

        // Regression: GetById routes must use the inferred "/{id}" shape, not a kebab-cased
        // fallback derived from the query name.
        var endpointPath = Path.Combine(widgetsDir, "GetWidgetById", "GetWidgetByIdEndpoint.cs");
        Assert.True(File.Exists(endpointPath), $"Expected generated endpoint at {endpointPath}");

        var endpointContent = File.ReadAllText(endpointPath);
        Assert.Contains("/api/v1/widgets/{id}", endpointContent);
        Assert.DoesNotContain("/api/v1/widgets/get-widget-by-id", endpointContent);
    }
}
