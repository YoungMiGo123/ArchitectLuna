using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/017, gap 7: index: true gives the database a plain index.</summary>
public sealed class IndexFieldTests
{
    private static string Configuration(string persistence, string file) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom($$"""
            solution: Workshop
            persistence: {{persistence}}
            features:
              - name: Jobs
                entities:
                  - name: Job
                    fields:
                      - { name: BookedFor, type: DateTimeOffset, index: true }
                      - { name: Code, type: string, unique: true, index: true }
                      - Notes: string?
            """)).Single(f => f.RelativePath.EndsWith(file, StringComparison.Ordinal)).Content;

    [Theory]
    [InlineData("efcore-postgres")]
    [InlineData("efcore-sqlserver")]
    public void EfCore_GetsHasIndex(string persistence)
    {
        var configuration = Configuration(persistence, "/JobConfiguration.cs");

        Assert.Contains("builder.HasIndex(x => x.BookedFor);", configuration);
        Assert.Contains("builder.HasIndex(x => x.Code).IsUnique()", configuration);
        Assert.DoesNotContain("builder.HasIndex(x => x.Code);", configuration); // one index, the unique one
        Assert.DoesNotContain("x.Notes", configuration);
    }

    [Fact]
    public void Marten_GetsAnIndex()
    {
        var registration = Configuration("marten", "/PersistenceRegistration.cs");

        Assert.Contains("options.Schema.For<Job>().Index(x => x.BookedFor);", registration);
        Assert.DoesNotContain("Index(x => x.Code);", registration);
    }
}
