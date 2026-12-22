using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// Every scaffold follows the container health conventions on any host: separate liveness/readiness/startup probes (liveness never
/// checks the database) and a non-root image. No deployment files are generated.
/// </summary>
public sealed class HealthProbeTests
{
    [Fact]
    public void HealthProbes_AreSeparated_AndLivenessNeverChecksDependencies()
    {
        var files = FoundationFiles.BuildAll(GenerationTestHarness.VerticalSliceContext(), "mediator");
        var endpoints = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/Common/EndpointExtensions.cs");
        var services = GenerationTestHarness.ContentOf(files, "src/BillingService.Api/ApiDependencyInjection.cs");

        Assert.Contains("app.MapHealthChecks(\"/health/live\", live);", endpoints);
        Assert.Contains("app.MapHealthChecks(\"/health/ready\", ready);", endpoints);
        Assert.Contains("app.MapHealthChecks(\"/health/startup\", ready);", endpoints);
        Assert.Contains("app.MapHealthChecks(\"/health\", live);", endpoints);
        Assert.Contains("Predicate = check => check.Tags.Contains(\"live\")", endpoints);
        // Two checks with one name stop the app at startup, so only ServiceDefaults registers "self".
        Assert.DoesNotContain("AddCheck(\"self\"", services);
        Assert.Contains(".AddCheck(\"self\", () => HealthCheckResult.Healthy(), [\"live\"])", AspireFiles.ServiceDefaultsExtensions);
    }

    [Fact]
    public void Image_RunsAsNonRoot_AndChecksLiveness()
    {
        var dockerfile = InfrastructureFiles.Dockerfile("BillingService");

        Assert.Contains("USER $APP_UID", dockerfile);
        Assert.Contains("http://localhost:8080/health/live", dockerfile);
    }
}
