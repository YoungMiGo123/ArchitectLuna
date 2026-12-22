using ArchitectLuna.Core.Editing;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>docs/plans/014, gap 2: `returns`, `collection` and `paged` on a bespoke query.</summary>
public sealed class QueryResultSpecTests
{
    private const string Yaml = """
        solution: Clinic
        features:
          - name: Reports
            queries:
              - name: AppointmentsByCustomer
                params: [CustomerId: Guid]
                returns: Appointment
                paged: true
              - name: FreeSlots
                params: [Date: DateOnly, RoomId: Guid]
                returns: [StartsAt: DateTimeOffset, "Minutes:int"]
                collection: true
              - name: Echo
                params: [Text: string]
          - name: Appointments
            entities:
              - name: Appointment
                fields: [CustomerId: Guid, StartsAt: DateTimeOffset]
        """;

    [Fact]
    public void Returns_BecomesTheResultShape_EvenForAnEntityInALaterFeature()
    {
        var queries = Build(Yaml).Model!.Features[0].Queries;

        Assert.Equal(("Appointment", true, true), (queries[0].Returns, queries[0].IsPaged, queries[0].IsCollection));
        Assert.Equal(new[] { "Id:Guid", "CustomerId:Guid", "StartsAt:DateTimeOffset" }, Shape(queries[0]));
        Assert.Equal((null, false, true), (queries[1].Returns, queries[1].IsPaged, queries[1].IsCollection));
        Assert.Equal(new[] { "StartsAt:DateTimeOffset", "Minutes:int" }, Shape(queries[1]));
        Assert.Equal((null, false, false), (queries[2].Returns, queries[2].IsPaged, queries[2].IsCollection));
        Assert.Empty(queries[2].ResultFields);
    }

    [Fact]
    public void SurvivesTheModelFileAndTheExportedSpec()
    {
        var model = Build(Yaml).Model!;
        var reloaded = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        Assert.True(SpecDiff.Compare(model, reloaded).IsEmpty);

        var exported = SpecWriter.Write(SpecExporter.Export(reloaded, "in-memory", "net10.0", "slnx"));
        Assert.Contains("returns: Appointment", exported);
        Assert.Contains("paged: true", exported);
        Assert.Contains("collection: true", exported);
        Assert.True(SpecDiff.Compare(model, Build(exported).Model!).IsEmpty);
    }

    [Theory]
    [InlineData("returns: Appointment", "returns: [CustomerId: Guid]")]
    [InlineData("paged: true", "collection: true")]
    [InlineData("\"Minutes:int\"", "\"Minutes:long\"")]
    public void AChangedResult_IsAChange(string from, string to)
    {
        Assert.Contains(from, Yaml);
        var diff = SpecDiff.Compare(Build(Yaml).Model!, Build(Yaml.Replace(from, to)).Model!);
        Assert.StartsWith("query Reports.", Assert.Single(diff.Changed));
    }

    [Fact]
    public void AddingAFieldToTheEntity_UpdatesTheQueriesThatReturnIt()
    {
        var model = Build(Yaml).Model!;
        ModelEditor.AddFieldToEntity(model, "Appointments", "Appointment", new FieldModel { Name = "Room", Type = "string" });
        Assert.Contains("Room:string", Shape(model.Features[0].Queries[0]));
    }

    [Theory]
    [InlineData("returns: Appointment", "returns: Apointment", "'Apointment' is not an entity")]
    [InlineData("returns: [StartsAt: DateTimeOffset, \"Minutes:int\"]", "", "say what it returns")]
    [InlineData("params: [CustomerId: Guid]", "params: [CustomerId: Guid, Page: int]", "adds Page and PageSize itself")]
    [InlineData("\"Minutes:int\"", "\"StartsAt:int\"", "returns 'StartsAt' more than once")]
    [InlineData("returns: [StartsAt: DateTimeOffset, \"Minutes:int\"]", "returns: []", "at least one field")]
    [InlineData("paged: true", "paged: maybe", "true or false")]
    public void Mistakes_AreExplained(string from, string to, string expected)
    {
        Assert.Contains(from, Yaml);
        var loaded = SpecLoader.Load(Yaml.Replace(from, to), SpecTestData.Vocabulary);
        var errors = loaded.Success ? SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.InMemory).Errors : loaded.Errors;
        Assert.Contains(errors, e => e.Contains(expected));
    }

    private static IEnumerable<string> Shape(QueryModel query) => query.ResultFields.Select(f => $"{f.Name}:{f.Type}");

    private static SpecBuildResult Build(string yaml)
    {
        var loaded = SpecLoader.Load(yaml, SpecTestData.Vocabulary);
        Assert.True(loaded.Success, string.Join("\n", loaded.Errors));
        var built = SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.InMemory);
        Assert.True(built.Success, string.Join("\n", built.Errors));
        return built;
    }
}
