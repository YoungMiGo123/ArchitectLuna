using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Entities named like their feature, another feature or a module compile, in CRUD handlers, in links
/// from other features and in hand-written handler bodies, and still do after `dotnet format`.
/// </summary>
public sealed class NameClashBuildTests
{
    private const string Spec = """
        solution: Depot
        adapter: ADAPTER
        persistence: PERSISTENCE
        architecture: ARCHITECTURE
        apiStyle: STYLE
        features:
          - name: Equipment
            entities:
              - { name: Equipment, fields: [Name: string] }
            commands:
              - { name: RetireEquipment, kind: update, fields: [Reason: string] }
            queries:
              - { name: SearchEquipment, params: [Name: string], returns: Equipment, collection: true }
          - name: Bookings
            module: Sales
            entities:
              - name: Booking
                fields: [{ name: EquipmentId, type: Guid, references: Equipment }]
            commands:
              - { name: ConfirmBooking, kind: update }
          - name: Stock
            module: Fleet
            entities:
              - { name: Fleet, fields: [Code: string] }
              - { name: Sheep, fields: [Tag: string] }
          - name: Sheep
            module: Fleet
            commands:
              - { name: CountSheep, kind: create, fields: [Pen: string] }
        """;

    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("mediator", "efcore-postgres", "clean-architecture", "controllers")]
    [InlineData("wolverine", "marten", "vertical-slice", "minimal-api")]
    [InlineData("wolverine", "in-memory", "clean-architecture", "controllers")]
    [InlineData("mediator", "efcore-sqlserver", "vertical-slice", "minimal-api")]
    public void EntityNamedLikeANamespace_Compiles(string adapter, string persistence, string architecture, string style)
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var spec = Path.Combine(workDir, "spec.yaml");
            File.WriteAllText(spec, Spec.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence).Replace("ARCHITECTURE", architecture).Replace("STYLE", style));
            var apply = ProcessRunner.RunCli(cli, workDir, "apply", spec);
            Assert.True(apply.ExitCode == 0, $"apply failed:\n{apply}");

            var root = Path.Combine(workDir, "Depot");
            foreach (var operation in new[] { "RetireEquipment", "SearchEquipment", "ConfirmBooking", "CountSheep" })
            {
                var path = Directory.GetFiles(Path.Combine(root, "src"), $"{operation}Handler.cs", SearchOption.AllDirectories).Single();
                File.WriteAllText(path, File.ReadAllText(path).Replace(
                    "throw new NotImplementedException();",
                    "throw new InvalidOperationException(new Equipment { Name = \"x\" }.Name + new Fleet().Code + new Sheep().Tag);"));
            }

            var build = ProcessRunner.RunDotnetBuild(root);
            Assert.True(build.ExitCode == 0, $"build failed:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }
}
