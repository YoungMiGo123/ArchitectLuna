using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using Xunit;

namespace ArchitectLuna.Core.Tests.Generation;

/// <summary>docs/plans/017, gap 14 (story 9.11): a string's maximum length sizes its column.</summary>
public sealed class ColumnSizesTests
{
    private static int? Size(string type, params string[] rules) =>
        ColumnSizes.MaxLength(new FieldModel { Name = "Name", Type = type, Rules = rules.ToList() });

    [Theory]
    [InlineData("string", "MaximumLength(200)", 200)]
    [InlineData("string?", "MaximumLength( 20 )", 20)]
    [InlineData("string", "Length(2, 50)", 50)]
    [InlineData("string", "Length(10)", 10)]
    public void TakesTheLimitFromTheRule(string type, string rule, int expected) => Assert.Equal(expected, Size(type, rule));

    [Fact]
    public void SeveralLimits_TheSmallestWins() => Assert.Equal(30, Size("string", "MaximumLength(100)", "Length(1, 30)"));

    [Theory]
    [InlineData("string", "MinimumLength(3)")]
    [InlineData("string", "MaximumLength(x => x.Limit)")]
    [InlineData("int", "MaximumLength(3)")]
    [InlineData("string", "NotEmpty().MaximumLength(3)")]
    public void NoLimit(string type, string rule) => Assert.Null(Size(type, rule));

    [Fact]
    public void ADefaultRuleCounts_ACurrencyHasThree() =>
        Assert.Equal(3, ColumnSizes.MaxLength(new FieldModel { Name = "Currency", Type = "string" }));

    [Fact]
    public void AnEnumIsSizedByItsConversion_NotHere() =>
        Assert.Null(ColumnSizes.MaxLength(new FieldModel { Name = "Status", Type = "enum", Values = new() { "Open" }, Rules = new() { "MaximumLength(3)" } }));
}
