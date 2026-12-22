using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>Plan 015: `apply` adds an EF Core migration when an entity changes, and only then. Needs no database.</summary>
public sealed class MigrationTests
{
    private const string Spec = """
        solution: Rental
        adapter: mediator
        persistence: efcore-postgres
        architecture: clean-architecture
        apiStyle: minimal-api
        features:
          - name: Stock
            entities:
              - name: Item
                fields: [Name: string]
        """;

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void Apply_AddsAMigration_WhenAnEntityChanges()
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            string Apply(string spec)
            {
                File.WriteAllText(Path.Combine(workDir, "rental.yaml"), spec);
                var result = ProcessRunner.RunCli(cli, workDir, "apply", "rental.yaml", "--no-format", "--allow-removals");
                Assert.True(result.ExitCode == 0, result.ToString());
                return result.ToString();
            }

            string[] Migrations() => Directory.GetFiles(Path.Combine(workDir, "Rental", "src", "Rental.Migrations", "Migrations"), "*_*.cs")
                .Where(f => !f.EndsWith(".Designer.cs", StringComparison.Ordinal)).Order().ToArray();

            Apply(Spec);
            Assert.EndsWith("_Initial.cs", Assert.Single(Migrations()));

            Apply(Spec);
            Assert.Single(Migrations());

            var withDeposit = Spec.Replace("[Name: string]", "[Name: string, DepositCents: \"int?\"]");
            Apply(withDeposit);
            Assert.Equal(2, Migrations().Length);
            Assert.EndsWith("_UpdateItem.cs", Migrations()[1]);
            Assert.Contains("AddColumn<int>", File.ReadAllText(Migrations()[1]));

            Assert.Contains("WITH ITS DATA", Apply(Spec));
            Assert.EndsWith("_UpdateItem2.cs", Migrations()[2]);

            var build = ProcessRunner.RunDotnetBuild(Path.Combine(workDir, "Rental"), TimeSpan.FromMinutes(5));
            Assert.True(build.ExitCode == 0, build.ToString());
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }
}
