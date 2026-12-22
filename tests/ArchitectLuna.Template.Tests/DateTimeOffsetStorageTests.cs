using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/015, gap 10: PostgreSQL only takes UTC, so EF Core converts every DateTimeOffset, in saves and in queries.</summary>
public sealed class DateTimeOffsetStorageTests
{
    [Theory]
    [InlineData("efcore-postgres", true)]
    [InlineData("efcore-sqlserver", false)] // datetimeoffset keeps the offset
    public void OnlyPostgresConverts(string persistence, bool converts)
    {
        var files = GenerationRunner.Produce(GenerationTestHarness.ModelFrom($"""
            solution: Rental
            persistence: {persistence}
            features:
              - name: Payments
                entities:
                  - name: Payment
                    fields: [PaidAt: DateTimeOffset]
            """));
        var context = files.Single(f => f.RelativePath.EndsWith("/RentalDbContext.cs", StringComparison.Ordinal)).Content;

        Assert.Equal(converts, context.Contains("configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcConverter>();"));
        Assert.Equal(converts, context.Contains("value => value.ToUniversalTime()"));
    }
}
