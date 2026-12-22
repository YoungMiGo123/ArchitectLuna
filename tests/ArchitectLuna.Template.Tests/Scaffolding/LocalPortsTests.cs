using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>docs/plans/014, gap 6: two generated solutions can run at the same time.</summary>
public sealed class LocalPortsTests
{
    [Fact]
    public void PortsDifferBetweenSolutions_AreStable_AndNeverOverlap()
    {
        var billing = All("Billing");
        Assert.Equal(billing, All("Billing"));
        Assert.Empty(billing.Intersect(All("Clinic")));

        foreach (var name in new[] { "Billing", "Clinic", "Shop", "LedgerService", "A" })
        {
            var ports = All(name);
            Assert.Equal(ports.Length, ports.Distinct().Count());
            Assert.All(ports, p => Assert.InRange(p, 10000, 32767)); // above that, systems hand ports out at random
        }
    }

    [Theory]
    [InlineData("efcore-postgres", PersistenceProvider.EfCorePostgres, "Port={0};", "{0}:5432")]
    [InlineData("marten", PersistenceProvider.Marten, "Port={0};", "{0}:5432")]
    [InlineData("efcore-sqlserver", PersistenceProvider.EfCoreSqlServer, "Server=localhost,{0};", "{0}:1433")]
    public void EveryFileAgrees(string name, PersistenceProvider provider, string connection, string mapping)
    {
        var ports = LocalPorts.For("Billing");
        var readme = SolutionReadme.Build(new SolutionReadme.Settings("Billing", "mediator", name, SolutionLayout.CleanArchitecture));
        var compose = InfrastructureFiles.DockerCompose("Billing", provider);

        Assert.Contains(string.Format(connection, ports.Database), InfrastructureFiles.AppSettingsDevelopment("Billing", provider));
        Assert.Contains($"\"{string.Format(mapping, ports.Database)}\"", compose);
        Assert.Contains($"port: {ports.Database})", AspireFiles.AppHostProgram("Billing", provider));
        Assert.Contains($"localhost:{ports.Database}", readme);

        Assert.Contains($"\"applicationUrl\": \"https://localhost:{ports.ApiHttps};http://localhost:{ports.ApiHttp}\"", InfrastructureFiles.LaunchSettings("Billing"));
        Assert.Contains($"http://localhost:{ports.ApiHttp}/swagger", readme);
        Assert.Contains($"\"{ports.ApiContainer}:8080\"", compose);
        Assert.Contains($"http://localhost:{ports.ApiContainer}", readme);

        foreach (var old in new[] { "localhost:5080", "localhost:5443", "localhost:8080", "\"5432:", "\"1433:", "localhost:5432", "localhost,1433" })
        {
            Assert.DoesNotContain(old, readme);
            Assert.DoesNotContain(old, compose.Replace("http://localhost:8080/health", string.Empty)); // that one runs inside the container
        }
    }

    private static int[] All(string solution)
    {
        var p = LocalPorts.For(solution);
        var d = AspireFiles.DashboardPorts(solution);
        return new[] { p.ApiHttp, p.ApiHttps, p.Database, p.ApiContainer, d.Http, d.Https, d.OtlpHttp, d.OtlpHttps, d.ResourceHttp, d.ResourceHttps };
    }
}
