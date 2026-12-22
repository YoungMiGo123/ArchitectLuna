using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// Every scaffold is Kubernetes-ready: separate liveness/readiness/startup probes (liveness never
/// checks the database), a non-root image, and a Deployment + Service wired to those probes.
/// </summary>
public sealed class KubernetesReadinessTests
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
        Assert.Contains("AddCheck(\"self\", () => HealthCheckResult.Healthy(), tags: new[] { \"live\" })", services);
    }

    [Theory]
    [InlineData(PersistenceProvider.EfCorePostgres, true)]
    [InlineData(PersistenceProvider.InMemory, false)]
    public void Manifest_WiresTheProbes_AndTheDatabaseSecretOnlyWhenNeeded(PersistenceProvider persistence, bool needsSecret)
    {
        var manifest = InfrastructureFiles.KubernetesManifest("BillingService", persistence);

        Assert.Contains("kind: Deployment", manifest);
        Assert.Contains("kind: Service", manifest);
        Assert.Contains("path: /health/startup", manifest);
        Assert.Contains("path: /health/live", manifest);
        Assert.Contains("path: /health/ready", manifest);
        Assert.Contains("runAsNonRoot: true", manifest);
        Assert.Contains("name: billing-service", manifest);
        Assert.Equal(needsSecret, manifest.Contains("secretKeyRef", StringComparison.Ordinal));
    }

    [Fact]
    public void Image_RunsAsNonRoot_AndChecksLiveness()
    {
        var dockerfile = InfrastructureFiles.Dockerfile("BillingService");

        Assert.Contains("USER $APP_UID", dockerfile);
        Assert.Contains("http://localhost:8080/health/live", dockerfile);
    }
}
