using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>docs/plans/014, gap 7: the generated health test skips itself when the app needs a database that isn't there.</summary>
public sealed class GeneratedHealthTestTests
{
    [Theory]
    [InlineData("wolverine", PersistenceProvider.Marten, true)]
    [InlineData("wolverine", PersistenceProvider.EfCorePostgres, true)] // Wolverine opens its message store at startup
    [InlineData("mediator", PersistenceProvider.EfCorePostgres, false)] // starts without its database
    [InlineData("mediator", PersistenceProvider.Marten, false)]
    [InlineData("wolverine", PersistenceProvider.InMemory, false)]
    [InlineData("mediator", PersistenceProvider.None, false)]
    public void OnlyAnAppThatNeedsItsDatabaseToStart_GetsASkippableTest(string adapter, PersistenceProvider provider, bool skippable)
    {
        var files = TestProjectScaffolder.ApiTestFiles("Billing", adapter, provider);

        Assert.Contains(skippable ? "[DatabaseFact]" : "[Fact]", files["HealthCheckTests.cs"]);
        Assert.Equal(skippable, files.ContainsKey("DatabaseFactAttribute.cs"));
        if (skippable)
        {
            Assert.Contains("Skip = $\"No database at", files["DatabaseFactAttribute.cs"]);
        }
    }
}
