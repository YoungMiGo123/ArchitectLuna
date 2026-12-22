using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Plan 015, gap 11: types and rules that won't compile are pointed out before apply.</summary>
public sealed class SpecWarningsTests
{
    private static IReadOnlyList<SpecDiagnostic> Check(string yaml)
    {
        var loaded = SpecLoader.Load(yaml, SpecTestData.Vocabulary);
        Assert.True(loaded.Success, string.Join("\n", loaded.Errors));
        return SpecWarnings.Check(loaded.Spec!, loaded.Source);
    }

    private static IReadOnlyList<SpecDiagnostic> CheckField(string field) =>
        Check($"solution: Shop\nfeatures: [{{ name: Orders, entities: [{{ name: Order, fields: [{field}] }}] }}]");

    [Fact]
    public void UnknownTypesAndRules_SayWhereTheyAre_AndWhatWasMeant()
    {
        var warnings = Check("""
            solution: Shop
            features:
              - name: Orders
                entities:
                  - name: Order
                    fields:
                      - Total: decimel
                      - "Color:Banana"
                      - name: Count
                        type: int
                        rules:
                          - NotEmpty()
                          - GreatrThan(0)
                commands:
                  - { name: ShipOrder, fields: [{ name: At, type: "Datetime?" }] }
                queries:
                  - name: LateOrders
                    params: [Days: integer]
                    returns: [Late: boolean]
            """);

        Assert.Equal(new (string, string?, int?, int?, string?)[]
        {
            (SpecErrorCodes.UnknownType, "features[0].entities[0].fields[0]", 7, 20, "decimal"),
            (SpecErrorCodes.UnknownType, "features[0].entities[0].fields[1]", 8, 13, null),
            (SpecErrorCodes.UnknownRule, "features[0].entities[0].fields[2].rules[1]", 13, 17, "GreaterThan"),
            (SpecErrorCodes.UnknownType, "features[0].commands[0].fields[0].type", 15, 55, "DateTime"),
            (SpecErrorCodes.UnknownType, "features[0].queries[0].params[0]", 18, 24, null),
            (SpecErrorCodes.UnknownType, "features[0].queries[0].returns[0]", 19, 25, null),
        }, warnings.Select(w => (w.Code, w.Path, w.Line, w.Column, w.Suggestion)));
        Assert.Contains("type 'decimel'", warnings[0].Message);
        Assert.Contains("rule 'GreatrThan'", warnings[2].Message);
    }

    [Theory]
    [InlineData("Tags: \"string[]\"")]
    [InlineData("Tags: \"List<string>\"")]
    [InlineData("Lookup: \"Dictionary<string, decimal?>\"")]
    [InlineData("{ name: At, type: \"DateTimeOffset?\" }")]
    [InlineData("{ name: Code, type: string, rules: ['Matches(\"^Foo(bar)$\").WithMessage(\"Call (us)\")'] }")]
    [InlineData("{ name: Kind, type: string, rules: ['Must(t => t is \"A\" or \"B\" && Check(t) > 3 && Other(t)).WithMessage(\"Use A.\")'] }")]
    [InlineData("{ name: Size, type: int, rules: [\"InclusiveBetween(1, 10).When(x => x.Code.Contains('(') || x.Code.Contains(')'))\"] }")]
    public void WhatCompiles_GetsNoWarning(string field) => Assert.Empty(CheckField(field));

    [Fact]
    public void Enums_AreKnownByName_AndMisspeltOnesAreNot()
    {
        var warnings = Check("""
            solution: Shop
            features:
              - name: Machines
                entities: [{ name: Machine, fields: [{ name: Status, type: enum, values: [Free, Rented] }] }]
                commands: [{ name: CheckMachine, kind: action, returns: [Now: MachineStatus, Then: MachineStatsu] }]
                queries: [{ name: ByStatus, params: [{ name: Status, type: "MachineStatus?", rules: [IsInEnm()] }] }]
            """);
        Assert.Equal(new[] { "MachineStatus", "IsInEnum" }, warnings.Select(w => w.Suggestion).Order(StringComparer.Ordinal).Reverse());
    }

    [Fact]
    public void OwnTypeInsideAKnownOne_IsNamed() =>
        Assert.Contains("type 'Money'", Assert.Single(CheckField("Prices: \"List<Money>\"")).Message);

    [Fact]
    public void EveryRuleTheToolSuggestsOrAdds_IsKnown()
    {
        Assert.All(SpecDefinition.CommonTypes, t => Assert.Empty(CheckField($"Value: \"{t}\"")));
        Assert.All(SpecDefinition.RuleExamples, r => Assert.Empty(CheckField($"{{ name: Value, type: string, rules: ['{r}'] }}")));
    }
}
