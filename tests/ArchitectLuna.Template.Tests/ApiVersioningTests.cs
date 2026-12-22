using ArchitectLuna.Cli.Commands;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/014, item 10: new solutions have a version in every URL; existing ones keep theirs.</summary>
public sealed class ApiVersioningTests : IDisposable
{
    private const string Yaml = """
        solution: Shop
        adapter: ADAPTER
        apiStyle: STYLE
        features:
          - name: Orders
            module: Sales
            entities:
              - name: Order
                fields: [Reference: string]
              - name: OrderLine
                fields: [Sku: string]
            commands:
              - name: CancelOrder
                kind: update
                route: /api/sales/orders/{id}/cancel
              - name: ImportOrders
                route: /hooks/orders
              - name: ReopenOrder
                kind: update
                route: /api/v2/sales/orders/{id}/reopen
            queries:
              - name: LateOrders
        """;

    private readonly string _folder = Directory.CreateTempSubdirectory("architect-luna-version").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void EveryRouteIsVersioned_ByDefault()
    {
        var routes = Routes(GenerationTestHarness.ModelFrom(Spec()));

        Assert.Contains("POST /api/v1/sales/orders", routes);
        Assert.Contains("PUT /api/v1/sales/orders/order-lines/{id}", routes);
        Assert.Contains("GET /api/v1/sales/orders/late-orders", routes);
        Assert.Contains("PUT /api/v1/sales/orders/{id}/cancel", routes); // an explicit /api route gets it too
        Assert.Contains("PUT /api/v2/sales/orders/{id}/reopen", routes); // unless it has one
        Assert.Contains("POST /hooks/orders", routes); // or isn't under /api
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void BothApiStyles_ServeTheSameVersionedRoutes(string adapter)
    {
        var minimal = string.Concat(GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Spec(adapter))).Select(f => f.Content));
        Assert.Contains("MapPost(\"/api/v1/sales/orders\"", minimal);
        Assert.Contains("MapPut(\"/api/v1/sales/orders/{id}/cancel\"", minimal);
        Assert.Contains("$\"/api/v1/sales/orders/{value.Id}\"", minimal);
        Assert.DoesNotContain("\"/api/sales", minimal);

        var controllers = string.Concat(GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Spec(adapter, "controllers"))).Select(f => f.Content));
        Assert.Contains("[Route(\"api/v1/sales/[controller]\")]", controllers);
        Assert.Contains("[Route(\"api/v1/sales/orders/[controller]\")]", controllers);
        Assert.Contains("[HttpPut(\"{id}/cancel\")]", controllers);
        Assert.Contains("[HttpPut(\"/api/v2/sales/orders/{id}/reopen\")]", controllers);
        Assert.Contains("[HttpPost(\"/hooks/orders\")]", controllers);
        Assert.Contains("$\"/api/v1/sales/orders/{value.Id}\"", controllers);
    }

    [Theory]
    [InlineData("none", "POST /api/sales/orders")]
    [InlineData("3", "POST /api/v3/sales/orders")]
    public void TheSpecCanChooseAnother(string value, string expected)
    {
        var model = GenerationTestHarness.ModelFrom(Spec() + $"\napiVersion: {value}");
        Assert.Contains(expected, Routes(model));

        var exported = SpecWriter.Write(SpecExporter.Export(ModelSerializer.Deserialize(ModelSerializer.Serialize(model)), "none", "net10.0", "slnx"));
        Assert.Contains($"apiVersion: {value}\n", exported);
        Assert.True(SpecDiff.Compare(model, GenerationTestHarness.ModelFrom(exported)).IsEmpty);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("v1")]
    [InlineData("1.5")]
    public void AnythingElse_IsAnError(string value) =>
        Assert.Contains("a whole number such as 1, or none", Assert.Single(SpecLoader.Load(Spec() + $"\napiVersion: {value}", SpecApplier.Vocabulary).Errors));

    [Fact]
    public void AnExistingSolution_KeepsItsRoutes_UntilTheSpecSetsAVersion()
    {
        // What an earlier release wrote: a model without the setting.
        var old = GenerationTestHarness.ModelFrom(Spec() + "\napiVersion: none");
        Directory.CreateDirectory(Path.Combine(_folder, "Shop", ".architect"));
        ModelSerializer.Save(Path.Combine(_folder, "Shop", ".architect", "model.yaml"), old);
        Assert.DoesNotContain("apiVersion", File.ReadAllText(Path.Combine(_folder, "Shop", ".architect", "model.yaml")));

        var spec = Path.Combine(_folder, "spec.yaml");
        File.WriteAllText(spec, Spec());
        var unchanged = SpecApplier.Assess(spec, null, allowRemovals: false);
        Assert.True(unchanged.Diff!.IsEmpty, string.Join(", ", unchanged.Diff.Changed));
        Assert.Contains("POST /api/sales/orders", Routes(unchanged.Desired!));
        Assert.Contains(ValidateCommand.Validate(spec).Endpoints, e => e.Route == "/api/sales/orders");

        File.WriteAllText(spec, Spec() + "\napiVersion: 1");
        var changed = SpecApplier.Assess(spec, null, allowRemovals: false);
        Assert.Equal(new[] { "apiVersion none -> 1 (every route changes)" }, changed.Diff!.Changed);
        Assert.Contains("POST /api/v1/sales/orders", Routes(changed.Desired!));
    }

    private static string Spec(string adapter = "mediator", string style = "minimal-api") =>
        Yaml.Replace("ADAPTER", adapter).Replace("STYLE", style);

    private static string[] Routes(ArchitectModel model) =>
        EndpointList.From(model).Select(e => $"{e.Method} {e.Route}").ToArray();
}
