using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// An entity named like a feature, module or operation (Equipment in Equipment) is hidden by that
/// namespace inside a handler. NameClashBuildTests compiles real ones; these pin who gets an alias.
/// </summary>
public class EntityNameClashTests
{
    private static Dictionary<string, string> Generate(string adapter, string persistence, string architecture, string apiStyle, string features) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom($"""
            solution: Depot
            adapter: {adapter}
            persistence: {persistence}
            architecture: {architecture}
            apiStyle: {apiStyle}
            features:
            {features}
            """)).ToDictionary(f => Path.GetFileName(f.RelativePath), f => f.Content);

    private const string Clashing = """
          - name: Equipment
            entities: [{ name: Equipment, fields: [Name: string] }]
            commands: [{ name: RetireEquipment, kind: update }]
          - name: Bookings
            module: Sales
            entities:
              - { name: Booking, fields: [{ name: EquipmentId, type: Guid, references: Equipment }] }
              - { name: Note, fields: [Text: string] }
            commands: [{ name: ConfirmBooking, kind: update }]
          - name: Assets
            module: Fleet
            entities: [{ name: Fleet, fields: [Code: string] }]
        """;

    public static TheoryData<string, string, string, string> Matrix()
    {
        var data = new TheoryData<string, string, string, string>();
        foreach (var adapter in new[] { "mediator", "wolverine" })
        foreach (var persistence in new[] { "in-memory", "efcore-postgres", "efcore-sqlserver", "marten" })
        foreach (var architecture in new[] { "clean-architecture", "vertical-slice" })
        foreach (var apiStyle in new[] { "minimal-api", "controllers" })
        {
            data.Add(adapter, persistence, architecture, apiStyle);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void ClashingEntities_GetAnAliasAfterTheNamespaceLine(string adapter, string persistence, string architecture, string apiStyle)
    {
        var files = Generate(adapter, persistence, architecture, apiStyle, Clashing);
        var domain = architecture == "vertical-slice" ? "Depot.Persistence" : "Depot.Domain";
        var folder = persistence == "marten" ? "Documents" : "Entities";
        var equipment = $"using Equipment = global::{domain}.{folder}.Equipment;";
        var fleet = $"using Fleet = global::{domain}.{folder}.Fleet;";

        var create = files["CreateEquipmentHandler.cs"];
        Assert.True(create.IndexOf(equipment, StringComparison.Ordinal) > create.IndexOf("namespace Depot", StringComparison.Ordinal));
        Assert.DoesNotContain(fleet, create);
        Assert.Contains(fleet, files["CreateFleetHandler.cs"]);

        // Code still to be written may need any entity, in any feature.
        foreach (var bespoke in new[] { "RetireEquipmentHandler.cs", "ConfirmBookingHandler.cs" })
        {
            Assert.Contains(equipment, files[bespoke]);
            Assert.Contains(fleet, files[bespoke]);
        }

        // An entity that doesn't clash: same file as before.
        Assert.DoesNotContain("global::", files["CreateNoteHandler.cs"]);
        Assert.DoesNotContain("IDE0005", files["CreateNoteHandler.cs"]);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void LinkToAClashingEntity_GetsTheAlias(string adapter) =>
        Assert.Contains("using Equipment = global::", Generate(adapter, "marten", "clean-architecture", "minimal-api", Clashing)["CreateBookingHandler.cs"]);

    [Fact]
    public void EntityNamedLikeAnOperation_GetsTheAlias() =>
        Assert.Contains("using Quote = global::", Generate("mediator", "in-memory", "clean-architecture", "minimal-api", """
              - name: Quotes
                entities: [{ name: Quote, fields: [Text: string] }]
                queries: [{ name: Quote, params: [Text: string] }]
            """)["CreateQuoteHandler.cs"]);

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void WithoutPersistence_NoEntityClassExists_SoNoAlias(string adapter) =>
        Assert.All(Generate(adapter, "none", "clean-architecture", "minimal-api", Clashing).Values, c => Assert.DoesNotContain("using Equipment =", c));

    [Theory]
    [MemberData(nameof(Matrix))]
    public void NamesThatDoNotClash_LeaveEveryFileAlone(string adapter, string persistence, string architecture, string apiStyle)
    {
        var files = Generate(adapter, persistence, architecture, apiStyle, """
              - name: Invoices
                entities: [{ name: Invoice, fields: [Number: string] }]
                commands: [{ name: VoidInvoice, kind: update }]
            """);
        Assert.All(files.Where(f => f.Key.EndsWith("Handler.cs", StringComparison.Ordinal)), f => Assert.DoesNotContain("here it means the entity", f.Value));
    }
}
