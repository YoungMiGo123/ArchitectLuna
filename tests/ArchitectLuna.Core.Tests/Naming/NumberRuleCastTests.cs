using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using Xunit;

namespace ArchitectLuna.Core.Tests.Naming;

/// <summary>docs/plans/017, gap 5: number rules compile on short, byte and float fields.</summary>
public sealed class NumberRuleCastTests
{
    [Theory]
    [InlineData("short", "InclusiveBetween(1950, 2100)", "InclusiveBetween((short)1950, (short)2100)")]
    [InlineData("short?", "GreaterThan(0)", "GreaterThan((short)0)")]
    [InlineData("byte", "LessThanOrEqualTo(10)", "LessThanOrEqualTo((byte)10)")]
    [InlineData("float", "GreaterThan(0.5)", "GreaterThan((float)0.5)")]
    [InlineData("float", "\"ExclusiveBetween(-1, 1)\"", "\"ExclusiveBetween(-1, 1)\"")] // not a rule call: left alone
    [InlineData("short", "GreaterThan(0).WithMessage(\"Too small\")", "GreaterThan((short)0).WithMessage(\"Too small\")")]
    [InlineData("short", "GreaterThan(x => x.Min)", "GreaterThan(x => x.Min)")]
    [InlineData("short", "NotEmpty()", "NotEmpty()")]
    [InlineData("int", "InclusiveBetween(1950, 2100)", "InclusiveBetween(1950, 2100)")]
    [InlineData("decimal", "GreaterThan(0)", "GreaterThan(0)")]
    public void CastsPlainNumbersToTheFieldType(string type, string rule, string expected) =>
        Assert.Equal(expected, DefaultValidationRules.CastNumbers(rule, type));

    [Fact]
    public void RulesFor_UsesTheCast() =>
        Assert.Contains("InclusiveBetween((short)1950, (short)2100)",
            DefaultValidationRules.RulesFor(new FieldModel { Name = "Year", Type = "short", Rules = ["InclusiveBetween(1950, 2100)"] }));
}
