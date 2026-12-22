using System.Text.Json.Nodes;
using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// What the real `dotnet format` does to generated files must never look like a hand edit, whoever runs
/// it; a real edit is reported and copied. (Everything else about this: Template.Tests.)
/// </summary>
public sealed class OverwrittenEditsTests
{
    private const string Spec = """
        solution: Shop
        adapter: ADAPTER
        persistence: PERSISTENCE
        architecture: ARCHITECTURE
        apiStyle: STYLE
        features:
          - name: Customers
            entities: [{ name: Customer, fields: [Name: string] }]
          - name: Orders
            entities: [{ name: Order, fields: [{ name: CustomerId, type: Guid, references: Customer }] }]
            commands: [{ name: ShipOrder, kind: update }]
            queries: [{ name: LateOrders, returns: Order, paged: true }]
        """;

    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("mediator", "efcore-postgres", "clean-architecture", "controllers")]
    [InlineData("wolverine", "marten", "vertical-slice", "minimal-api")]
    public void FormattingIsNeverAnEdit_AndARealEditIsBackedUp(string adapter, string persistence, string architecture, string style)
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var yaml = Spec.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence).Replace("ARCHITECTURE", architecture).Replace("STYLE", style);
            var spec = Path.Combine(workDir, "spec.yaml");
            var grown = Path.Combine(workDir, "grown.yaml");
            File.WriteAllText(spec, yaml);
            File.WriteAllText(grown, yaml.Replace("[Name: string]", "[Name: string, Phone: string?]"));
            var root = Path.Combine(workDir, "Shop");

            JsonNode Json(params string[] args)
            {
                var run = ProcessRunner.RunCli(cli, workDir, args);
                Assert.True(run.ExitCode == 0, $"{args[0]} failed:\n{run}");
                return JsonNode.Parse(run.StandardOutput)!;
            }

            void AssertNoEdits() => Assert.Empty(Json("plan", grown, "--json")["files"]!["overwrittenEdits"]!.AsArray());

            Assert.Empty(Json("apply", spec, "--json")["files"]!["overwrittenEdits"]!.AsArray());
            AssertNoEdits();

            // Applied without formatting, then formatted by the user.
            Json("apply", spec, "--json", "--no-format");
            AssertNoEdits();
            var format = ProcessRunner.Run("dotnet", new[] { "format" }, root);
            Assert.True(format.ExitCode == 0, $"dotnet format failed:\n{format}");
            AssertNoEdits();

            var result = Directory.GetFiles(root, "ShipOrderResult.cs", SearchOption.AllDirectories).Single();
            File.WriteAllText(result, File.ReadAllText(result) + "public sealed record Mine;\n");
            var lost = Assert.Single(Json("apply", grown, "--json")["files"]!["overwrittenEdits"]!.AsArray())!;
            Assert.EndsWith("ShipOrderResult.cs", (string)lost["path"]!);
            Assert.Contains("record Mine", File.ReadAllText(Path.Combine(root, (string)lost["backup"]!)));
            AssertNoEdits();

            var build = ProcessRunner.RunDotnetBuild(root);
            Assert.True(build.ExitCode == 0, $"build failed:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }
}
