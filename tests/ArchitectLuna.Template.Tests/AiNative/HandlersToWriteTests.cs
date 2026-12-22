using ArchitectLuna.Cli.Commands;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>docs/plans/014, gap 8: a handler leaves `handlersToWrite` once somebody has written it.</summary>
public sealed class HandlersToWriteTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("architect-luna-handlers").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData("mediator", "in-memory", "vertical-slice")]
    [InlineData("wolverine", "marten", "clean-architecture")]
    [InlineData("mediator", "none", "clean-architecture")]
    public void AWrittenHandler_IsNoLongerListed(string adapter, string persistence, string architecture)
    {
        var spec = Path.Combine(_folder, "spec.yaml");
        var yaml = $$"""
            solution: Shop
            adapter: {{adapter}}
            persistence: {{persistence}}
            architecture: {{architecture}}
            features:
              - name: Orders
                commands: [{ name: ShipOrder, route: /api/orders/ship }, { name: HoldOrder, route: /api/orders/hold }]
                queries: [{ name: LateOrders }]
            """;
        File.WriteAllText(spec, yaml);
        Assert.Equal(new[] { "HoldOrder", "LateOrders", "ShipOrder" }, Listed(spec)); // no solution yet: all of them

        var root = Path.Combine(_folder, "Shop");
        Generate(root, yaml);
        Assert.Equal(new[] { "HoldOrder", "LateOrders", "ShipOrder" }, Listed(spec)); // still the generated stubs

        var handler = Directory.GetFiles(root, "ShipOrderHandler.cs", SearchOption.AllDirectories).Single();
        File.WriteAllText(handler, File.ReadAllText(handler).Replace("throw new NotImplementedException();", "return Shipped();"));
        File.Delete(Directory.GetFiles(root, "LateOrdersHandler.cs", SearchOption.AllDirectories).Single());
        Assert.Equal(new[] { "HoldOrder", "LateOrders" }, Listed(spec));

        Generate(root, yaml); // regenerating records new hashes; the written one stays written
        Assert.Equal(new[] { "HoldOrder", "LateOrders" }, Listed(spec));

        // A service added to the 'services' region isn't a handler body.
        handler = Directory.GetFiles(root, "HoldOrderHandler.cs", SearchOption.AllDirectories).Single();
        File.WriteAllText(handler, File.ReadAllText(handler).Replace("// <architect:region name=\"services\">", "// <architect:region name=\"services\">\n IClock clock,"));
        Assert.Equal(new[] { "HoldOrder", "LateOrders" }, Listed(spec));
    }

    private static string[] Listed(string spec)
    {
        var plan = SpecApplier.Assess(spec, null, allowRemovals: false);
        Assert.True(plan.CanProceed, plan.Heading + string.Join("\n", plan.Errors));
        var planned = Operations(SpecReports.PlanJson(plan, null, SpecPlanner.Endpoints(plan)));
        Assert.Equal(planned, Operations(SpecReports.ApplyJson(new SpecApplier.ApplyResult(plan, 0, plan.Errors, null))));
        Assert.Equal(planned, Operations(SpecReports.ValidateJson(ValidateCommand.Validate(spec))));
        return planned;
    }

    private static string[] Operations(System.Text.Json.Nodes.JsonObject json) =>
        json["handlersToWrite"]!.AsArray().Select(h => (string)h!["operation"]!).Order(StringComparer.Ordinal).ToArray();

    private static void Generate(string root, string yaml)
    {
        Directory.CreateDirectory(Path.Combine(root, ".architect"));
        var modelPath = Path.Combine(root, ".architect", "model.yaml");
        ModelSerializer.Save(modelPath, GenerationTestHarness.ModelFrom(yaml));
        Assert.True(GenerationRunner.Run(root, modelPath, format: false));
    }
}
