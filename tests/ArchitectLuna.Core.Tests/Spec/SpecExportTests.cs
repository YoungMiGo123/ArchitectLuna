using ArchitectLuna.Core.Editing;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Story 1.5: exporting a spec from a model, and getting the same model back.</summary>
public sealed class SpecExportTests
{
    [Fact]
    public void Export_ThenLoadAndBuild_GivesTheSameModel()
    {
        var original = SpecModelBuilder.Build(SpecTestData.Load(SpecTestData.Billing), PersistenceProvider.EfCorePostgres).Model!;

        var yaml = SpecWriter.Write(SpecExporter.Export(original, "efcore-postgres", "net10.0", "sln"));
        var roundTripped = SpecModelBuilder.Build(SpecTestData.Load(yaml), PersistenceProvider.EfCorePostgres).Model!;

        Assert.Equal(ModelSerializer.Serialize(original), ModelSerializer.Serialize(roundTripped));
        Assert.True(SpecDiff.Compare(original, roundTripped).IsEmpty);
    }

    [Fact]
    public void Export_ModelBuiltWithAddCommands_RoundTrips()
    {
        var model = new ArchitectModel
        {
            SolutionName = "Legacy",
            Namespace = "Legacy",
            Adapter = "wolverine",
            Persistence = PersistenceProvider.Marten,
            Layout = SolutionLayout.VerticalSlice,
            Features = new List<FeatureModel>(),
        };
        ModelEditor.AddFeature(model, "Reports");
        ModelEditor.AddCommand(model, "Reports", "Archive", CommandKind.Delete, new List<FieldModel>());
        ModelEditor.AddCommand(model, "Reports", "Rename", CommandKind.Update, new List<FieldModel> { new() { Name = "Title", Type = "string" } });
        ModelEditor.AddQuery(model, "Reports", "Monthly", new List<ParamModel> { new() { Name = "Month", Type = "int" } });
        ModelEditor.AddEntity(model, "Reports", new EntityModel
        {
            Name = "Report",
            Fields = new List<FieldModel> { new() { Name = "Title", Type = "string", Rules = new List<string> { "NotEmpty()", "InclusiveBetween(1, 10)" } } },
        });

        var yaml = SpecWriter.Write(SpecExporter.Export(model, "marten", "net10.0", "slnx"));
        var rebuilt = SpecModelBuilder.Build(SpecTestData.Load(yaml), PersistenceProvider.Marten).Model!;

        Assert.True(SpecDiff.Compare(model, rebuilt).IsEmpty, yaml);
        Assert.DoesNotContain("CreateReport", yaml);
        Assert.Contains("- Title: string", yaml);
        Assert.Contains("- InclusiveBetween(1, 10)", yaml);
    }

    [Fact]
    public void Write_IsDeterministic()
    {
        var spec = SpecTestData.Load(SpecTestData.Billing);

        Assert.Equal(SpecWriter.Write(spec), SpecWriter.Write(SpecTestData.Load(SpecWriter.Write(spec))));
    }
}
