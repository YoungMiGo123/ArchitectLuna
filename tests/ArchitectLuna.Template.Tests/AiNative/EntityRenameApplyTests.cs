using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>
/// docs/plans/017, gap 13 (story 9.10): `plan` and `apply` on an entity renamed with renamedFrom. Its files get the
/// new name, its hand-written code goes with them, and nothing asks for --allow-removals.
/// </summary>
public sealed class EntityRenameApplyTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("architect-luna-entity-rename").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string Yaml(string architecture, string customer, string links) => $$"""
        solution: Shop
        persistence: in-memory
        architecture: {{architecture}}
        features:
          - name: Customers
            entities:
              - {{customer}}
                fields: [Name: string, Email: string]
          - name: Vehicles
            entities:
              - name: Vehicle
                fields: [{ name: CustomerId, type: Guid, references: {{links}} }]
        """;

    [Theory]
    [InlineData("clean-architecture")]
    [InlineData("vertical-slice")]
    public void HandWrittenCode_MovesToTheRenamedFiles(string architecture)
    {
        var modelPath = Path.Combine(_root, ".architect", "model.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
        ModelSerializer.Save(modelPath, GenerationTestHarness.ModelFrom(Yaml(architecture, "name: Customer", "Customer")));
        Assert.True(GenerationRunner.Run(_root, modelPath, format: false));

        var oldHandler = Directory.GetFiles(_root, "CreateCustomerHandler.cs", SearchOption.AllDirectories).Single();
        var generated = File.ReadAllText(oldHandler);
        var edited = generated.Replace("// <architect:region name=\"handler-body\">", "// <architect:region name=\"handler-body\">\n        // hand-written: Customer names are trimmed (CustomerResult stays)");
        Assert.NotEqual(generated, edited);
        File.WriteAllText(oldHandler, edited);

        var spec = Path.Combine(_root, "solution.yaml");
        File.WriteAllText(spec, Yaml(architecture, "name: Client\n        renamedFrom: Customer", "Client"));

        var plan = SpecApplier.Assess(spec, null, allowRemovals: false);
        Assert.Equal(0, plan.ExitCode);
        var files = SpecPlanner.Files(plan)!;
        var moved = Assert.Single(files.Moved);
        Assert.EndsWith("CreateCustomerHandler.cs", moved.From, StringComparison.Ordinal);
        Assert.EndsWith("CreateClientHandler.cs", moved.To, StringComparison.Ordinal);
        Assert.Empty(files.Leftovers);
        Assert.DoesNotContain(files.Delete, d => d.HandEdited);

        var result = SpecApplier.Apply(new SpecApplier.Options(spec, null, AllowRemovals: false, Format: false));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(new[] { "entity Customers.Customer -> Client" }, result.Assessment.Diff!.Renamed);
        var move = Assert.Single(result.Moved);
        Assert.Equal(moved, (move.From, move.To));
        Assert.True(File.Exists(Path.Combine(_root, move.BackupPath)));
        Assert.Empty(result.Leftovers);
        Assert.Contains(result.StaleRegions, r => r.Contains("CreateClientHandler.cs", StringComparison.Ordinal));
        Assert.Empty(Directory.GetFiles(_root, "*Customer*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(".architect", StringComparison.Ordinal)));

        var handler = File.ReadAllText(Directory.GetFiles(_root, "CreateClientHandler.cs", SearchOption.AllDirectories).Single());
        Assert.Contains("// hand-written: Client names are trimmed (ClientResult stays)", handler);
        Assert.Contains("class CreateClientHandler", handler);

        var json = SpecReports.ApplyJson(result);
        Assert.EndsWith("CreateClientHandler.cs", (string)json["files"]!["moved"]![0]!["to"]!, StringComparison.Ordinal);

        // Applying again changes nothing, though renamedFrom stays.
        var again = SpecApplier.Apply(new SpecApplier.Options(spec, null, AllowRemovals: false, Format: false));
        Assert.Equal(0, again.ExitCode);
        Assert.True(again.Assessment.Diff!.IsEmpty);
        Assert.Empty(again.Moved);
        Assert.Empty(again.Pruned);
    }
}
