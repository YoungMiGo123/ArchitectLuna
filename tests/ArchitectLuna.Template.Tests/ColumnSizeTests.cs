using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/017, gap 14 (story 9.11): MaximumLength sizes the EF Core column.</summary>
public sealed class ColumnSizeTests
{
    private static string Configuration(string persistence) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom($$"""
            solution: Workshop
            persistence: {{persistence}}
            features:
              - name: Customers
                entities:
                  - name: Customer
                    fields:
                      - { name: FullName, type: string, rules: [MaximumLength(200)] }
                      - { name: Code, type: string, rules: ["Length(2, 8)"], default: AB }
                      - Currency: string
                      - Notes: string?
                      - { name: Tier, type: enum, values: [Basic, Gold] }
            """)).Single(f => f.RelativePath.EndsWith("/CustomerConfiguration.cs", StringComparison.Ordinal)).Content;

    [Theory]
    [InlineData("efcore-postgres")]
    [InlineData("efcore-sqlserver")]
    public void EfCore_GetsHasMaxLength(string persistence)
    {
        var configuration = Configuration(persistence);

        Assert.Contains("builder.Property(x => x.FullName).HasMaxLength(200);", configuration);
        Assert.Contains("builder.Property(x => x.Code).HasMaxLength(8).HasDefaultValue(\"AB\").ValueGeneratedNever();", configuration);
        Assert.Contains("builder.Property(x => x.Currency).HasMaxLength(3);", configuration); // the default rule
        Assert.Contains("builder.Property(x => x.Tier).HasConversion<string>()", configuration);
        Assert.DoesNotContain("x.Tier).HasConversion<string>().HasMaxLength", configuration);
        Assert.DoesNotContain("x.Notes", configuration);
    }
}
