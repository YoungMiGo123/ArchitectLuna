using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// Story 9.3 (docs/plans/021-filter-lists-by-link.md): an entity's paged list takes each of its links as an
/// optional query-string filter (<c>GET /api/v1/vehicles?customerId=...</c>), with every adapter, provider and
/// API style, and without changing a route.
/// </summary>
public sealed class ListFilterTests
{
    private const string Yaml = """
        solution: Workshop
        adapter: ADAPTER
        persistence: PERSISTENCE
        apiStyle: STYLE
        features:
          - name: Vehicles
            entities:
              - name: Vehicle
                behaviours: [softDelete]
                fields:
                  - { name: CustomerId, type: Guid, references: Customer }
                  - { name: MechanicId, type: Guid?, references: Mechanic }
                  - Registration: string
          - name: Customers
            entities:
              - name: Customer
                fields: [Name: string]
              - name: Mechanic
                fields: [Name: string]
        """;

    public static TheoryData<string, string, string> Combinations()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var adapter in new[] { "mediator", "wolverine" })
        {
            foreach (var persistence in new[] { "in-memory", "efcore-postgres", "efcore-sqlserver", "marten" })
            {
                foreach (var style in new[] { "minimal-api", "controllers" })
                {
                    data.Add(adapter, persistence, style);
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void TheList_TakesEachLinkAsAnOptionalFilter(string adapter, string persistence, string style)
    {
        var files = Generate(adapter, persistence, style);

        var query = Content(files, "GetAllVehiclesQuery.cs");
        Assert.Contains("int Page = 1, int PageSize = 20, Guid? CustomerId = null, Guid? MechanicId = null", query);

        var handler = Content(files, "GetAllVehiclesHandler.cs");
        Assert.Contains("if (message.CustomerId is { } customerId)", handler);
        Assert.Contains("query = query.Where(x => x.CustomerId == customerId);", handler);
        Assert.Contains("if (message.MechanicId is { } mechanicId)", handler);
        Assert.Contains("query = query.Where(x => x.MechanicId == mechanicId);", handler);
        Assert.True(handler.IndexOf("customerId)", StringComparison.Ordinal) < handler.IndexOf("totalCount", StringComparison.Ordinal), "the count is of the filtered list");
    }

    [Theory]
    [MemberData(nameof(Combinations))]
    public void NoRouteChanges(string adapter, string persistence, string style)
    {
        var with = Generate(adapter, persistence, style);
        var without = GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Spec(adapter, persistence, style, links: false)));
        var surface = style == "controllers" ? (Func<IReadOnlyList<GeneratedFile>, IReadOnlyList<string>>)HttpSurface.Controllers : HttpSurface.MinimalApi;
        Assert.Equal(surface(without), surface(with));
        Assert.Contains("GET /api/v1/vehicles", surface(with));
    }

    [Theory]
    [InlineData("minimal-api", "[AsParameters] GetAllVehiclesQuery query")]
    [InlineData("controllers", "[FromQuery] GetAllVehiclesQuery query")]
    public void TheWholeQueryComesFromTheQueryString(string style, string binding)
    {
        var files = Generate("mediator", "in-memory", style);
        Assert.Contains(files, f => f.Content.Contains(binding, StringComparison.Ordinal));
    }

    [Fact]
    public void Marten_KeepsLeavingSoftDeletedRowsOut()
    {
        var handler = Content(Generate("wolverine", "marten", "minimal-api"), "GetAllVehiclesHandler.cs");
        Assert.Contains("IQueryable<Vehicle> query = session.Query<Vehicle>().Where(x => !x.IsDeleted);", handler);
    }

    [Fact]
    public void AnEntityWithoutLinks_KeepsItsList()
    {
        var files = Generate("mediator", "efcore-postgres", "minimal-api");
        var query = Content(files, "GetAllCustomersQuery.cs");
        Assert.DoesNotContain("= null", query);
        Assert.Contains("var totalCount = await dbContext.Customers.LongCountAsync(cancellationToken);", Content(files, "GetAllCustomersHandler.cs"));
    }

    [Fact]
    public void ALinkNamedLikeALocal_GetsAnotherName()
    {
        var model = GenerationTestHarness.ModelFrom("""
            solution: Shop
            persistence: in-memory
            features:
              - name: Pages
                entities:
                  - name: Page
                    fields: [Title: string]
                  - name: Widget
                    fields:
                      - { name: Query, type: Guid, references: Page }
            """);
        var handler = Content(GenerationRunner.Produce(model), "GetAllWidgetsHandler.cs");
        Assert.Contains("if (message.Query is { } queryFilter)", handler);
    }

    private static string Spec(string adapter, string persistence, string style, bool links = true)
    {
        var yaml = Yaml.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence).Replace("STYLE", style);
        return links ? yaml : yaml.Replace(", references: Customer", string.Empty).Replace(", references: Mechanic", string.Empty);
    }

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string persistence, string style) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Spec(adapter, persistence, style)));
}
