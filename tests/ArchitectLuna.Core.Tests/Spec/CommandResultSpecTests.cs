using ArchitectLuna.Core.Editing;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>docs/plans/015, gap 2: `returns` and `collection` on a bespoke command.</summary>
public sealed class CommandResultSpecTests
{
    private const string Yaml = """
        solution: Rentals
        features:
          - name: Desk
            commands:
              - name: OpenBooking
                fields: [CustomerId: Guid]
                returns: Booking
              - name: ExtendBooking
                kind: update
                route: /api/desk/{id}/extend
                fields: [Days: int]
                returns: [EndsOn: DateOnly, "Total:decimal"]
              - name: SplitBooking
                kind: update
                route: /api/desk/{id}/split
                returns: Booking
                collection: true
              - name: CloseBooking
                kind: update
                route: /api/desk/{id}/close
              - name: QuoteBooking
                kind: action
                route: /api/desk/quote
                fields: [Days: int]
                returns: [Total: decimal]
              - name: DropBooking
                kind: delete
          - name: Bookings
            entities:
              - name: Booking
                fields: [CustomerId: Guid, EndsOn: DateOnly]
        """;

    [Fact]
    public void Returns_BecomesTheResultShape_EvenForAnEntityInALaterFeature()
    {
        var commands = Build(Yaml).Model!.Features[0].Commands;

        Assert.Equal(("Booking", false), (commands[0].Returns, commands[0].IsCollection));
        Assert.Equal(new[] { "Id:Guid", "CustomerId:Guid", "EndsOn:DateOnly" }, Shape(commands[0]));
        Assert.Equal((null, false), (commands[1].Returns, commands[1].IsCollection));
        Assert.Equal(new[] { "EndsOn:DateOnly", "Total:decimal" }, Shape(commands[1]));
        Assert.Equal(("Booking", true), (commands[2].Returns, commands[2].IsCollection));
        Assert.Empty(commands[3].ResultFields);
        Assert.Equal(CommandKind.Action, commands[4].Kind);
        Assert.Equal(new[] { "Days" }, commands[4].Fields.Select(f => f.Name));
    }

    [Fact]
    public void SurvivesTheModelFileAndTheExportedSpec()
    {
        var model = Build(Yaml).Model!;
        var reloaded = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        Assert.True(SpecDiff.Compare(model, reloaded).IsEmpty);

        var exported = SpecWriter.Write(SpecExporter.Export(reloaded, "in-memory", "net10.0", "slnx"));
        Assert.Contains("returns: Booking", exported);
        Assert.Contains("collection: true", exported);
        Assert.Contains("kind: action", exported);
        Assert.True(SpecDiff.Compare(model, Build(exported).Model!).IsEmpty);
    }

    [Fact]
    public void ACommandWithoutReturns_KeepsItsModelFile()
    {
        var model = Build("solution: S\nfeatures: [{ name: Desk, commands: [{ name: Ping }] }]").Model!;
        var yaml = ModelSerializer.Serialize(model);
        Assert.DoesNotContain("returns", yaml);
        Assert.DoesNotContain("resultFields", yaml);
        Assert.DoesNotContain("isCollection", yaml);
    }

    [Theory]
    [InlineData("returns: [EndsOn: DateOnly, \"Total:decimal\"]", "returns: Booking")]
    [InlineData("\"Total:decimal\"", "\"Total:long\"")]
    [InlineData("collection: true", "collection: false")]
    public void AChangedResult_IsAChange(string from, string to)
    {
        Assert.Contains(from, Yaml);
        var diff = SpecDiff.Compare(Build(Yaml).Model!, Build(Yaml.Replace(from, to)).Model!);
        Assert.StartsWith("command Desk.", Assert.Single(diff.Changed));
    }

    [Fact]
    public void AddingAFieldToTheEntity_UpdatesTheCommandsThatReturnIt()
    {
        var model = Build(Yaml).Model!;
        ModelEditor.AddFieldToEntity(model, "Bookings", "Booking", new FieldModel { Name = "Notes", Type = "string" });
        Assert.Contains("Notes:string", Shape(model.Features[0].Commands[0]));
    }

    [Theory]
    [InlineData("fields: [CustomerId: Guid]\n        returns: Booking", "returns: Boking", "'Boking' is not an entity")]
    [InlineData("\"Total:decimal\"", "\"EndsOn:decimal\"", "returns 'EndsOn' more than once")]
    [InlineData("returns: [EndsOn: DateOnly, \"Total:decimal\"]", "returns: []", "at least one field")]
    [InlineData("returns: [EndsOn: DateOnly, \"Total:decimal\"]", "collection: true", "must say what it returns")]
    [InlineData("returns: [EndsOn: DateOnly, \"Total:decimal\"]", "paged: true", "unknown key 'paged'")]
    [InlineData("fields: [CustomerId: Guid]\n        returns: Booking", "returns: [Total: decimal]", "Location header is made from the result's Id")]
    [InlineData("fields: [CustomerId: Guid]\n        returns: Booking", "returns: Booking\n        collection: true", "Location header is made from the result's Id")]
    [InlineData("fields: [CustomerId: Guid]\n        returns: Booking", "returns: [Total: decimal]", "kind: action")]
    [InlineData("returns: [Total: decimal]", "", "an action must say what it returns")]
    [InlineData("kind: delete", "kind: delete\n        returns: Booking", "a delete answers 204 without a body")]
    public void Mistakes_AreExplained(string from, string to, string expected)
    {
        Assert.Contains(from, Yaml);
        var loaded = SpecLoader.Load(Yaml.Replace(from, to), SpecTestData.Vocabulary);
        var errors = loaded.Success ? SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.InMemory).Errors : loaded.Errors;
        Assert.Contains(errors, e => e.Contains(expected));
    }

    private static IEnumerable<string> Shape(CommandModel command) => command.ResultFields.Select(f => $"{f.Name}:{f.Type}");

    private static SpecBuildResult Build(string yaml)
    {
        var loaded = SpecLoader.Load(yaml, SpecTestData.Vocabulary);
        Assert.True(loaded.Success, string.Join("\n", loaded.Errors));
        var built = SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.InMemory);
        Assert.True(built.Success, string.Join("\n", built.Errors));
        return built;
    }
}
