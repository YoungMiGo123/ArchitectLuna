using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Core.Model;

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
    // Each Create*Tests method writes the project (with its pinned package references) and
    // returns its solution-relative path; the caller adds all projects to the solution in one
    // `dotnet sln add` call.

    /// <summary>Packages every unit-test project gets.</summary>
    public static readonly IReadOnlyList<string> UnitTestPackages = new[] { "Microsoft.NET.Test.Sdk", "xunit", "xunit.runner.visualstudio" };

    /// <summary>Packages the Api integration-test project gets (unit-test packages + WebApplicationFactory).</summary>
    public static readonly IReadOnlyList<string> ApiTestPackages = UnitTestPackages.Append("Microsoft.AspNetCore.Mvc.Testing").ToArray();

    public static string CreateApiTests(string root, string solutionName, string apiCsprojRelativePath, string adapterName, PersistenceProvider provider, DatabaseApplyMode applyMode, string targetFramework = TargetFrameworks.Default)
    {
        var projectDir = Path.Combine(root, "tests", $"{solutionName}.Api.Tests");
        Directory.CreateDirectory(projectDir);

        var csprojPath = Path.Combine(projectDir, $"{solutionName}.Api.Tests.csproj");
        var reference = RelativePosix(Path.Combine(root, apiCsprojRelativePath), projectDir);
        File.WriteAllText(csprojPath, ProjectFiles.TestProject(new[] { reference }));

        foreach (var (name, content) in ApiTestFiles(solutionName, adapterName, provider, applyMode))
        {
            File.WriteAllText(Path.Combine(projectDir, name), content);
        }

        SolutionScaffolder.AddPackages(csprojPath, ApiTestPackages, targetFramework);
        return Path.Combine("tests", $"{solutionName}.Api.Tests", $"{solutionName}.Api.Tests.csproj");
    }

    public static string CreateApplicationTests(string root, string solutionName, string applicationCsprojRelativePath, string targetFramework = TargetFrameworks.Default)
    {
        var projectDir = Path.Combine(root, "tests", $"{solutionName}.Application.Tests");
        Directory.CreateDirectory(projectDir);

        var csprojPath = Path.Combine(projectDir, $"{solutionName}.Application.Tests.csproj");
        var reference = RelativePosix(Path.Combine(root, applicationCsprojRelativePath), projectDir);
        File.WriteAllText(csprojPath, ProjectFiles.TestProject(new[] { reference }));

        File.WriteAllText(Path.Combine(projectDir, "SmokeTests.cs"), BuildApplicationSmokeTests(solutionName));

        SolutionScaffolder.AddPackages(csprojPath, UnitTestPackages, targetFramework);
        return Path.Combine("tests", $"{solutionName}.Application.Tests", $"{solutionName}.Application.Tests.csproj");
    }

    public static string CreateInfrastructureTests(string root, string solutionName, string infrastructureCsprojRelativePath, string targetFramework = TargetFrameworks.Default)
    {
        var projectDir = Path.Combine(root, "tests", $"{solutionName}.Infrastructure.Tests");
        Directory.CreateDirectory(projectDir);

        var csprojPath = Path.Combine(projectDir, $"{solutionName}.Infrastructure.Tests.csproj");
        var reference = RelativePosix(Path.Combine(root, infrastructureCsprojRelativePath), projectDir);
        File.WriteAllText(csprojPath, ProjectFiles.TestProject(new[] { reference }));

        File.WriteAllText(Path.Combine(projectDir, "SystemDateTimeProviderTests.cs"), BuildInfrastructureSmokeTests(solutionName));

        SolutionScaffolder.AddPackages(csprojPath, UnitTestPackages, targetFramework);
        return Path.Combine("tests", $"{solutionName}.Infrastructure.Tests", $"{solutionName}.Infrastructure.Tests.csproj");
    }

    /// <summary>
    /// The Api tests start the whole app. When that takes a running database, they use
    /// <c>[DatabaseFact]</c>, which reports them as skipped (not passed) if there is none.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ApiTestFiles(string solutionName, string adapterName, PersistenceProvider provider, DatabaseApplyMode applyMode)
    {
        var needsDatabase = InfrastructureFiles.NeedsConnectionString(provider)
            && (applyMode == DatabaseApplyMode.OnStartup || MessagingIntegration.Applies(adapterName, provider));
        var files = new Dictionary<string, string> { ["HealthCheckTests.cs"] = BuildHealthCheckTests(solutionName, needsDatabase ? "DatabaseFact" : "Fact") };
        if (needsDatabase)
        {
            files["DatabaseFactAttribute.cs"] = BuildDatabaseFactAttribute(solutionName, provider);
        }

        return files;
    }

    private static string BuildDatabaseFactAttribute(string solutionName, PersistenceProvider provider)
    {
        var address = provider == PersistenceProvider.EfCoreSqlServer
            ? """
                        var server = $"{settings["Server"]}".Split(',');
                        var (host, port) = (server[0], server.Length > 1 ? int.Parse(server[1]) : 1433);
              """
            : """
                        var host = $"{settings["Host"]}";
                        var port = settings.TryGetValue("Port", out var value) ? int.Parse($"{value}") : 5432;
              """;

        return $$"""
        using System.Data.Common;
        using System.Net.Sockets;
        using System.Runtime.CompilerServices;
        using Microsoft.Extensions.Configuration;
        using Xunit;

        namespace {{solutionName}}.Api.Tests;

        /// <summary>
        /// A test that starts the app, which needs its database. Without one the test is reported as
        /// skipped, with the reason. The address is the one the app uses: ConnectionStrings__Default, or
        /// else the Api's appsettings.Development.json. In CI, start a database so that these tests run.
        /// </summary>
        public sealed class DatabaseFactAttribute : FactAttribute
        {
            public DatabaseFactAttribute([CallerFilePath] string testFile = "")
            {
                var api = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(testFile)!, "..", "..", "src", "{{solutionName}}.Api"));
                var connectionString = new ConfigurationBuilder()
                    .AddJsonFile(Path.Combine(api, "appsettings.Development.json"), optional: true)
                    .AddEnvironmentVariables()
                    .Build()
                    .GetConnectionString("Default");
                var settings = new DbConnectionStringBuilder { ConnectionString = connectionString };
        {{address}}

                try
                {
                    using var client = new TcpClient();
                    if (client.ConnectAsync(host, port).Wait(TimeSpan.FromSeconds(2)))
                    {
                        return;
                    }
                }
                catch (AggregateException)
                {
                    // Nothing is listening.
                }

                Skip = $"No database at {host}:{port}. Start it with 'docker compose up -d db', or set ConnectionStrings__Default.";
            }
        }
        """;
    }

    private static string BuildHealthCheckTests(string solutionName, string fact) =>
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

            [{{fact}}]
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
