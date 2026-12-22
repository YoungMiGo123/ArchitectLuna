using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>
/// docs/plans/011-aspire-apphost-and-solution-readme.md: every scaffolded solution gets a
/// {Solution}.AppHost that runs the Api with the database its persistence option needs (connection
/// string handed over by Aspire) and a README. Telemetry lives in the Api, not in a ServiceDefaults project.
/// </summary>
public sealed class AspireAppHostTests
{
    public static IEnumerable<object[]> EveryOptionCombination()
    {
        foreach (var adapter in AdapterRegistry.KnownAdapters)
        foreach (var persistence in PersistenceRegistry.KnownProviders)
        foreach (var layout in new[] { SolutionLayout.CleanArchitecture, SolutionLayout.VerticalSlice })
        foreach (var apiStyle in new[] { ApiStyle.MinimalApi, ApiStyle.Controllers })
        foreach (var framework in TargetFrameworks.Supported)
        {
            yield return new object[] { adapter, persistence, layout, apiStyle, framework };
        }
    }

    [Theory]
    [MemberData(nameof(EveryOptionCombination))]
    public void EveryOptionCombination_GetsAnAppHost_Telemetry_AndAReadme(string adapter, string persistence, SolutionLayout layout, ApiStyle apiStyle, string framework)
    {
        var provider = PersistenceRegistry.ParseProvider(persistence);
        var files = AspireFiles.BuildAll("Billing", provider, framework).ToDictionary(f => f.RelativePath, f => f.Content);

        Assert.Contains("src/Billing.AppHost/Billing.AppHost.csproj", files.Keys);
        Assert.Contains("src/Billing.AppHost/AppHost.cs", files.Keys);
        Assert.Contains("src/Billing.AppHost/Properties/launchSettings.json", files.Keys);
        Assert.DoesNotContain(files.Keys, path => path.Contains("ServiceDefaults", StringComparison.Ordinal));
        Assert.Contains("builder.AddDotnetProject(\"api\", \"../Billing.Api/Billing.Api.csproj\")", files["src/Billing.AppHost/AppHost.cs"]);

        var context = layout == SolutionLayout.CleanArchitecture
            ? GenerationTestHarness.CleanArchitectureContext()
            : GenerationTestHarness.VerticalSliceContext();
        var program = ProgramCsBuilder.BuildProgramCs(context, adapter);
        // Telemetry first: it registers the log provider Serilog forwards to.
        Assert.Contains("builder.AddApiTelemetry();\nbuilder.Host.UseApiLogging(", program.ReplaceLineEndings("\n"));

        var readme = SolutionReadme.Build(new SolutionReadme.Settings("Billing", adapter, persistence, layout, apiStyle, DatabaseApplyMode.Manual, framework, "Billing.slnx"));
        Assert.Contains("dotnet run --project src/Billing.AppHost", readme);
        Assert.Contains("| `src/Billing.AppHost` |", readme);
    }

    [Theory]
    [InlineData("efcore-postgres", "Aspire.Hosting.PostgreSQL", "AddPostgres(\"postgres\"", "AddDatabase(\"billing\")")]
    [InlineData("marten", "Aspire.Hosting.PostgreSQL", "AddPostgres(\"postgres\"", "AddDatabase(\"billing\")")]
    [InlineData("efcore-sqlserver", "Aspire.Hosting.SqlServer", "AddSqlServer(\"sqlserver\"", "AddDatabase(\"Billing\")")]
    public void DatabaseProviders_StartTheirDatabase_AndHandTheApiItsConnectionString(string persistence, string package, string addServer, string addDatabase)
    {
        var provider = PersistenceRegistry.ParseProvider(persistence);
        var appHost = AspireFiles.AppHostProgram("Billing", provider);
        var csproj = AspireFiles.AppHostProject("Billing", provider);

        Assert.Contains($"<PackageReference Include=\"{package}\" Version=\"17.0.2\" />", csproj);
        Assert.Contains(addServer, appHost);
        Assert.Contains($"port: {LocalPorts.For("Billing").Database})", appHost);
        Assert.Contains(".WithDataVolume()", appHost);
        Assert.Contains(addDatabase, appHost);
        // ConnectionStrings:Default is what every persistence provider's AddPersistence reads.
        Assert.Contains(".WithReference(database, \"Default\")", appHost);
        Assert.Contains(".WaitFor(database);", appHost);
        Assert.Contains("password: databasePassword", appHost);
        Assert.Contains("\"db-password\"", AspireFiles.AppHostAppSettings(provider));
    }

    [Theory]
    [InlineData(PersistenceProvider.InMemory)]
    [InlineData(PersistenceProvider.None)]
    public void ProvidersWithoutADatabase_RunJustTheApi(PersistenceProvider provider)
    {
        var appHost = AspireFiles.AppHostProgram("Billing", provider);
        var csproj = AspireFiles.AppHostProject("Billing", provider);

        Assert.DoesNotContain("WithReference", appHost);
        Assert.DoesNotContain("AddDatabase", appHost);
        Assert.DoesNotContain("Aspire.Hosting.PostgreSQL", csproj);
        Assert.DoesNotContain("Aspire.Hosting.SqlServer", csproj);
        Assert.Contains(".WithHttpHealthCheck(\"/health/ready\")", appHost);
    }

    [Fact]
    public void AppHostDatabase_MatchesDockerCompose_AndOnlyDevelopmentSettingsHoldAConnectionString()
    {
        foreach (var provider in new[] { PersistenceProvider.EfCorePostgres, PersistenceProvider.Marten, PersistenceProvider.EfCoreSqlServer })
        {
            var compose = InfrastructureFiles.DockerCompose("Billing", provider);
            var port = LocalPorts.For("Billing").Database;

            Assert.Contains($"\"{port}:{(provider == PersistenceProvider.EfCoreSqlServer ? 1433 : 5432)}\"", compose);
            Assert.Contains(AspireFiles.DatabaseName("Billing", provider), compose);

            var written = AspireFiles.BuildAll("Billing", provider).Select(f => f.Content)
                .Append(InfrastructureFiles.AppSettings);
            Assert.All(written, content => Assert.DoesNotContain("Password=", content));

            // One development connection string works for docker-compose.yml's database and the AppHost's.
            var connection = System.Text.Json.JsonDocument.Parse(InfrastructureFiles.AppSettingsDevelopment("Billing", provider))
                .RootElement.GetProperty("ConnectionStrings").GetProperty("Default").GetString()!;
            Assert.Contains(AspireFiles.DatabaseName("Billing", provider), connection);
            Assert.Contains(System.Text.RegularExpressions.Regex.Match(connection, "Password=([^;]+)").Groups[1].Value, compose);
            Assert.EndsWith($"Password={AspireFiles.DatabasePassword(provider)}", connection.Replace(";TrustServerCertificate=True", ""));
            Assert.Contains($"-password\": \"{AspireFiles.DatabasePassword(provider)}\"", AspireFiles.AppHostAppSettings(provider));
        }
    }

    [Theory]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    public void EveryAspirePackage_IsPinned(string framework)
    {
        var pinned = TargetFrameworks.PinnedPackages(framework);
        var packages = SolutionScaffolder.SharedApiPackages
            .Concat(AspireFiles.AppHostPackages(PersistenceProvider.EfCorePostgres))
            .Concat(AspireFiles.AppHostPackages(PersistenceProvider.EfCoreSqlServer));

        foreach (var package in packages)
        {
            Assert.Contains(package, pinned);
        }
    }

    [Fact]
    public void Telemetry_ExportsOnlyWhenConfigured_AndReceivesSerilogsEvents()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var telemetry = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Common/TelemetryExtensions.cs");

        Assert.Contains("builder.Configuration[\"OTEL_EXPORTER_OTLP_ENDPOINT\"]", telemetry);
        Assert.Contains("StartsWithSegments(\"/health\")", telemetry);
        // Without this Serilog replaces the log pipeline and OpenTelemetry gets no logs at all.
        Assert.Contains("writeToProviders: true", GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Common/LoggingExtensions.cs"));
    }

    [Fact]
    public void LaunchSettings_HttpProfileComesFirst_AndAllowsPlainHttp()
    {
        var settings = AspireFiles.AppHostLaunchSettings("Billing");

        Assert.True(settings.IndexOf("\"http\":", StringComparison.Ordinal) < settings.IndexOf("\"https\":", StringComparison.Ordinal));
        Assert.Contains("\"ASPIRE_ALLOW_UNSECURED_TRANSPORT\": \"true\"", settings);
        Assert.Equal(AspireFiles.AppHostLaunchSettings("Billing"), settings);
    }

    [Fact]
    public void Output_IsDeterministicPerSolution()
    {
        Assert.Equal(AspireFiles.UserSecretsId("Billing"), AspireFiles.UserSecretsId("Billing"));
        Assert.NotEqual(AspireFiles.UserSecretsId("Billing"), AspireFiles.UserSecretsId("Orders"));
        Assert.True(Guid.TryParse(AspireFiles.UserSecretsId("Billing"), out _));
    }
}
