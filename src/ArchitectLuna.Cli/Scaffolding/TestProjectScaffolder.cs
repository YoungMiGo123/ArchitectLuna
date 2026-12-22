namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// Scaffolds the xUnit test project(s) every generated solution ships with — never left as a
/// "mission for later". Vertical slice gets one project (Api.Tests, since there's only one source
/// project to test); Clean Architecture gets three (Application.Tests for handler/validator unit
/// tests, Infrastructure.Tests for technical implementations, Api.Tests for endpoint-level
/// integration tests via WebApplicationFactory).
/// </summary>
public static class TestProjectScaffolder
{
    /// <summary>Packages every unit-test project gets.</summary>
    public static readonly IReadOnlyList<string> UnitTestPackages = new[] { "Microsoft.NET.Test.Sdk", "xunit", "xunit.runner.visualstudio" };

    /// <summary>Packages the Api integration-test project gets (unit-test packages + WebApplicationFactory).</summary>
    public static readonly IReadOnlyList<string> ApiTestPackages = UnitTestPackages.Append("Microsoft.AspNetCore.Mvc.Testing").ToArray();

    public static void CreateApiTests(string root, string solutionName, string apiCsprojRelativePath, string targetFramework = TargetFrameworks.Default)
    {
        var projectDir = Path.Combine(root, "tests", $"{solutionName}.Api.Tests");
        Directory.CreateDirectory(projectDir);

        var csprojPath = Path.Combine(projectDir, $"{solutionName}.Api.Tests.csproj");
        var reference = RelativePosix(Path.Combine(root, apiCsprojRelativePath), projectDir);
        File.WriteAllText(csprojPath, ProjectFiles.TestProject(new[] { reference }));

        File.WriteAllText(Path.Combine(projectDir, "HealthCheckTests.cs"), BuildHealthCheckTests(solutionName));

        SolutionScaffolder.RunDotnet(root, "sln", "add", Path.Combine("tests", $"{solutionName}.Api.Tests", $"{solutionName}.Api.Tests.csproj"));
        foreach (var package in ApiTestPackages)
        {
            SolutionScaffolder.AddPackage(root, csprojPath, package, targetFramework);
        }
    }

    public static void CreateApplicationTests(string root, string solutionName, string applicationCsprojRelativePath, string targetFramework = TargetFrameworks.Default)
    {
        var projectDir = Path.Combine(root, "tests", $"{solutionName}.Application.Tests");
        Directory.CreateDirectory(projectDir);

        var csprojPath = Path.Combine(projectDir, $"{solutionName}.Application.Tests.csproj");
        var reference = RelativePosix(Path.Combine(root, applicationCsprojRelativePath), projectDir);
        File.WriteAllText(csprojPath, ProjectFiles.TestProject(new[] { reference }));

        File.WriteAllText(Path.Combine(projectDir, "SmokeTests.cs"), BuildApplicationSmokeTests(solutionName));

        SolutionScaffolder.RunDotnet(root, "sln", "add", Path.Combine("tests", $"{solutionName}.Application.Tests", $"{solutionName}.Application.Tests.csproj"));
        foreach (var package in UnitTestPackages)
        {
            SolutionScaffolder.AddPackage(root, csprojPath, package, targetFramework);
        }
    }

    public static void CreateInfrastructureTests(string root, string solutionName, string infrastructureCsprojRelativePath, string targetFramework = TargetFrameworks.Default)
    {
        var projectDir = Path.Combine(root, "tests", $"{solutionName}.Infrastructure.Tests");
        Directory.CreateDirectory(projectDir);

        var csprojPath = Path.Combine(projectDir, $"{solutionName}.Infrastructure.Tests.csproj");
        var reference = RelativePosix(Path.Combine(root, infrastructureCsprojRelativePath), projectDir);
        File.WriteAllText(csprojPath, ProjectFiles.TestProject(new[] { reference }));

        File.WriteAllText(Path.Combine(projectDir, "SystemDateTimeProviderTests.cs"), BuildInfrastructureSmokeTests(solutionName));

        SolutionScaffolder.RunDotnet(root, "sln", "add", Path.Combine("tests", $"{solutionName}.Infrastructure.Tests", $"{solutionName}.Infrastructure.Tests.csproj"));
        foreach (var package in UnitTestPackages)
        {
            SolutionScaffolder.AddPackage(root, csprojPath, package, targetFramework);
        }
    }

    private static string BuildHealthCheckTests(string solutionName) =>
        $$"""
        using System.Net;
        using Microsoft.AspNetCore.Mvc.Testing;
        using Xunit;

        namespace {{solutionName}}.Api.Tests;

        public sealed class HealthCheckTests : IClassFixture<WebApplicationFactory<Program>>
        {
            private readonly WebApplicationFactory<Program> _factory;

            public HealthCheckTests(WebApplicationFactory<Program> factory)
            {
                _factory = factory;
            }

            [Fact]
            public async Task HealthEndpoint_ReturnsOk()
            {
                var client = _factory.CreateClient();
                var response = await client.GetAsync("/health");
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }
        """;

    private static string BuildApplicationSmokeTests(string solutionName) =>
        $$"""
        using Xunit;

        namespace {{solutionName}}.Application.Tests;

        public sealed class SmokeTests
        {
            [Fact]
            public void ApplicationAssembly_Loads()
            {
                Assert.NotNull(typeof({{solutionName}}.Application.ApplicationDependencyInjection));
            }
        }
        """;

    private static string BuildInfrastructureSmokeTests(string solutionName) =>
        $$"""
        using {{solutionName}}.Infrastructure.Services;
        using Xunit;

        namespace {{solutionName}}.Infrastructure.Tests;

        public sealed class SystemDateTimeProviderTests
        {
            [Fact]
            public void UtcNow_ReturnsCurrentUtcTime()
            {
                var provider = new SystemDateTimeProvider();

                var before = DateTime.UtcNow;
                var value = provider.UtcNow;
                var after = DateTime.UtcNow;

                Assert.InRange(value, before, after);
            }
        }
        """;

    /// <summary>Relative path from <paramref name="fromDir"/> to <paramref name="toFile"/>, always with forward slashes (MSBuild accepts either, but this keeps generated .csproj content deterministic across OSes).</summary>
    private static string RelativePosix(string toFile, string fromDir) =>
        Path.GetRelativePath(fromDir, toFile).Replace('\\', '/');
}
