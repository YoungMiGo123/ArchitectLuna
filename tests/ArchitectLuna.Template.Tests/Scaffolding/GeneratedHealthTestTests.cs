using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>docs/plans/014, gap 7: the generated health test skips itself when the app needs a database that isn't there.</summary>
public sealed class GeneratedHealthTestTests
{
    [Theory]
    [InlineData("mediator", PersistenceProvider.Marten, DatabaseApplyMode.OnStartup, true)]
    [InlineData("mediator", PersistenceProvider.EfCoreSqlServer, DatabaseApplyMode.OnStartup, true)]
    [InlineData("wolverine", PersistenceProvider.EfCorePostgres, DatabaseApplyMode.Manual, true)] // Wolverine opens its message store at startup
    [InlineData("mediator", PersistenceProvider.EfCorePostgres, DatabaseApplyMode.Manual, false)] // starts without its database
    [InlineData("wolverine", PersistenceProvider.InMemory, DatabaseApplyMode.OnStartup, false)]
    [InlineData("mediator", PersistenceProvider.None, DatabaseApplyMode.OnStartup, false)]
    public void OnlyAnAppThatNeedsItsDatabaseToStart_GetsASkippableTest(string adapter, PersistenceProvider provider, DatabaseApplyMode mode, bool skippable)
    {
        var files = TestProjectScaffolder.ApiTestFiles("Billing", adapter, provider, mode);

        Assert.Contains(skippable ? "[DatabaseFact]" : "[Fact]", files["HealthCheckTests.cs"]);
        Assert.Equal(skippable, files.ContainsKey("DatabaseFactAttribute.cs"));
        if (skippable)
        {
            Assert.Contains("Skip = $\"No database at", files["DatabaseFactAttribute.cs"]);
        }
    }
}
