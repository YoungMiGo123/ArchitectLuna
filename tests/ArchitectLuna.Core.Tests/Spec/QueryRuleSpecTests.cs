using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>docs/plans/015, gap 16: `rules` on query parameters.</summary>
public sealed class QueryRuleSpecTests
{
    private const string Yaml = """
        solution: Rentals
        features:
          - name: Equipment
            queries:
              - name: SearchAvailable
                params:
                  - StartDate: DateOnly
                  - { name: EndDate, type: DateOnly, rules: ["GreaterThan(x => x.StartDate)"] }
                returns: [Name: string]
                collection: true
        """;

    [Fact]
    public void SurviveTheModelFileAndTheExportedSpec()
    {
        var model = Build(Yaml);
        var parameters = model.Features[0].Queries[0].Params;
        Assert.Empty(parameters[0].Rules);
        Assert.Equal(new[] { "GreaterThan(x => x.StartDate)" }, parameters[1].Rules);

        var yaml = ModelSerializer.Serialize(model);
        Assert.Single(yaml.Split('\n'), line => line.Trim() == "rules:");
        var reloaded = ModelSerializer.Deserialize(yaml);
        Assert.True(SpecDiff.Compare(model, reloaded).IsEmpty);

        var exported = SpecWriter.Write(SpecExporter.Export(reloaded, "in-memory", "net10.0", "slnx"));
        Assert.True(SpecDiff.Compare(model, Build(exported)).IsEmpty, exported);
    }

    [Fact]
    public void AChangedRule_IsAChange()
    {
        var diff = SpecDiff.Compare(Build(Yaml), Build(Yaml.Replace("GreaterThan(", "GreaterThanOrEqualTo(")));
        Assert.Equal("query Equipment.SearchAvailable", Assert.Single(diff.Changed));
    }

    [Fact]
    public void AResultField_StillTakesNoRules()
    {
        var loaded = SpecLoader.Load(Yaml.Replace("returns: [Name: string]", "returns: [{ name: Name, type: string, rules: [NotEmpty()] }]"), SpecTestData.Vocabulary);
        Assert.Contains("unknown key 'rules'", Assert.Single(loaded.Errors));
    }

    private static ArchitectModel Build(string yaml)
    {
        var loaded = SpecLoader.Load(yaml, SpecTestData.Vocabulary);
        Assert.True(loaded.Success, string.Join("\n", loaded.Errors));
        var built = SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.InMemory);
        Assert.True(built.Success, string.Join("\n", built.Errors));
        return built.Model!;
    }
}
