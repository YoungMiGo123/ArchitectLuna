using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Spectre.Console;
using Xunit;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>Plan 015, gap 20: a refused removal says what goes, what happens to the data and how to allow it.</summary>
public sealed class RemovalMessageTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("architect-luna-removal").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("efcore-postgres", "Its column and data stay in the database until a migration drops them", "Its table and rows stay")]
    [InlineData("efcore-sqlserver", "Its column and data stay in the database until a migration drops them", "Its table and rows stay")]
    [InlineData("marten", "Stored documents keep the old value until each is next saved", "Its documents stay in the database")]
    [InlineData("in-memory", "gone when the app restarts", "gone when the app restarts")]
    [InlineData("none", "No stored data is affected", "No stored data is affected")]
    public void RefusedRemoval_ExplainsItself(string persistence, string field, string table)
    {
        string Yaml(string features) => $"solution: Shop\npersistence: {persistence}\nfeatures:\n{features}";
        var before = Yaml("""
              - name: Customers
                entities:
                  - { name: Customer, fields: [Name: string, Phone: string] }
                  - { name: Address, fields: [Street: string] }
                commands: [{ name: MergeCustomers }]
              - { name: Parcels, module: Shipping, entities: [{ name: Parcel }] }
              - { name: Reports, queries: [{ name: Totals }] }
            """);
        var root = Path.Combine(_folder, "Shop");
        Directory.CreateDirectory(Path.Combine(root, ".architect"));
        ModelSerializer.Save(Path.Combine(root, ".architect", "model.yaml"), GenerationTestHarness.ModelFrom(before));
        var spec = Path.Combine(_folder, "spec.yaml");
        File.WriteAllText(spec, Yaml("  - { name: Customers, entities: [{ name: Customer, fields: [Name: string] }] }"));

        var refused = SpecApplier.Assess(spec, null, allowRemovals: false);

        Assert.Equal(2, refused.ExitCode);
        Assert.All(refused.Errors, e => Assert.EndsWith("To allow it: --allow-removals (CLI) or allowRemovals: true (MCP).", e.Message));
        string Message(string start) => Assert.Single(refused.Errors, e => e.Message.StartsWith(start + " is no longer in the spec.")).Message;
        Assert.Contains(field, Message("field Customers.Customer.Phone"));
        Assert.Contains(table, Message("entity Customers.Address"));
        Assert.Contains(table, Message("feature Shipping/Parcels"));
        Assert.Contains("No stored data is affected", Message("command Customers.MergeCustomers"));
        Assert.Contains("No stored data is affected", Message("feature Reports"));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    public void Plan_AsksForTheFlag_OnlyWhenApplyWouldRefuse(int exitCode, bool asks)
    {
        // Files can go without anything leaving the spec: a command that lost its last field has no request class.
        var spec = SpecLoader.Load("solution: Shop", SpecApplier.Vocabulary).Spec;
        var files = new SpecPlanner.FilePlan(false, [], 1, [new SpecPlanner.FileToDelete("src/ShipOrderRequest.cs", false)], [], []);
        AnsiConsole.Record();
        SpecReports.PrintPlan(new SpecApplier.Assessment { Spec = spec, SpecPath = "shop.yaml", ExitCode = exitCode }, files, [], allowRemovals: false);
        var printed = string.Join(' ', AnsiConsole.ExportText().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)); // undo wrapping

        // The recording may still hold the other case, so only the last plan counts.
        Assert.StartsWith(asks ? "1 to delete (needs --allow-removals)." : "1 to delete.", printed[printed.LastIndexOf("1 to delete", StringComparison.Ordinal)..]);
    }
}
