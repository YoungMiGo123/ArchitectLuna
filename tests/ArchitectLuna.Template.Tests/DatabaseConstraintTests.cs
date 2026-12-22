using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.ProtectedRegions;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/015, gap 7: hand-written constraints survive `apply`, and breaking one is a 409.</summary>
public sealed class DatabaseConstraintTests
{
    private const string Yaml = """
        solution: Rental
        persistence: PERSISTENCE
        features:
          - name: Bookings
            entities:
              - name: Booking
                fields: [Reference: string]
        """;

    private const string OwnCode = "builder.HasIndex(x => x.Reference);";

    [Theory]
    [InlineData("efcore-postgres")]
    [InlineData("efcore-sqlserver")]
    public void HandWrittenConfiguration_SurvivesRegeneration(string persistence)
    {
        var generated = Configuration(persistence);
        var edited = generated.Replace("        // </architect:region>", $"        {OwnCode}\n        // </architect:region>");
        Assert.NotEqual(generated, edited);

        var first = ProtectedRegionMerger.MergeTracked(generated, null, new Dictionary<string, string>());
        var second = ProtectedRegionMerger.MergeTracked(generated, edited, first.RegionHashes);

        Assert.Contains(OwnCode, second.Content);
        Assert.Empty(second.StaleRegions);
        Assert.True(generated.IndexOf("HasKey", StringComparison.Ordinal) < generated.IndexOf("<architect:region", StringComparison.Ordinal), "hand-written code runs last, so it can override");
    }

    [Fact]
    public void AConfigurationFromBeforeTheRegion_GetsOne()
    {
        var generated = Configuration("efcore-postgres");
        var old = string.Join("\n", generated.Split('\n').Where(l => !l.Contains("//")));

        var merged = ProtectedRegionMerger.MergeTracked(generated, old, new Dictionary<string, string>());

        Assert.Equal(generated, merged.Content);
        Assert.Equal("configuration", Assert.Single(merged.RegionHashes).Key);
    }

    [Fact]
    public void ABrokenConstraint_IsAConflict_WithoutDetails()
    {
        var handler = FoundationFiles.BuildProblemDetailsExceptionHandler(GenerationTestHarness.CleanArchitectureContext());

        // PostgreSQL (EF Core and Marten): foreign key (18 reports RESTRICT apart), unique, check, exclusion. SQL Server: foreign key/check, unique.
        Assert.Contains("\"23001\" or \"23503\" or \"23505\" or \"23514\" or \"23P01\"", handler);
        Assert.Contains("547 or 2601 or 2627", handler);

        var start = handler.IndexOf("_ when IsConstraintViolation(exception)", StringComparison.Ordinal);
        var conflict = handler[start..handler.IndexOf("},", start, StringComparison.Ordinal)];
        Assert.Contains("Status409Conflict", conflict);
        Assert.DoesNotContain("exception.Message", conflict);
    }

    private static string Configuration(string persistence) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml.Replace("PERSISTENCE", persistence)))
            .Single(f => f.RelativePath.EndsWith("/BookingConfiguration.cs", StringComparison.Ordinal)).Content;
}
