using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// docs/plans/017, gap 1: a result that holds an entity's fields is built by generated code (From, Projection),
/// so a handler written against it keeps compiling when the entity gains or loses a field.
/// </summary>
public sealed class ResultFactoryTests
{
    private static string Yaml(string adapter, string persistence, string architecture, string fields) => $$"""
        solution: Workshop
        adapter: {{adapter}}
        persistence: {{persistence}}
        architecture: {{architecture}}
        features:
          - name: Vehicles
            entities:
              - name: Vehicle
                fields: [{{fields}}]
            commands:
              - { name: Retire, kind: update, returns: Vehicle }
              - { name: Rename, kind: update, fields: [Name: string] }
            queries:
              - { name: ListByMake, params: [Make: string], returns: Vehicle, collection: true }
              - { name: CountByMake, params: [Make: string], returns: [Count: int] }
        """;

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    [Theory]
    [InlineData("mediator", "efcore-postgres", "clean-architecture", "Workshop.Domain.Entities")]
    [InlineData("wolverine", "efcore-sqlserver", "vertical-slice", "Workshop.Persistence.Entities")]
    [InlineData("mediator", "in-memory", "clean-architecture", "Workshop.Domain.Entities")]
    [InlineData("wolverine", "marten", "clean-architecture", "Workshop.Domain.Documents")]
    public void EntityResults_GetFromAndProjection(string adapter, string persistence, string architecture, string entityNamespace)
    {
        var files = GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml(adapter, persistence, architecture, "Make: string, Year: short")));
        var vehicle = $"global::{entityNamespace}.Vehicle";

        foreach (var result in new[] { "RetireResult", "ListByMakeResult", "GetVehicleByIdResult", "GetAllVehiclesResult" })
        {
            var record = Content(files, result + ".cs");
            Assert.Contains($"public static {result} From({vehicle} entity) => new(entity.Id, entity.Make, entity.Year);", record);
            Assert.Contains($"Expression<global::System.Func<{vehicle}, {result}>> Projection {{ get; }} =", record);
        }

        // Not one entity's fields: no factory.
        Assert.DoesNotContain("From(", Content(files, "RenameResult.cs"));
        Assert.DoesNotContain("From(", Content(files, "CountByMakeResult.cs"));
        Assert.DoesNotContain("From(", Content(files, "CreateVehicleResult.cs"));
    }

    [Fact]
    public void FactoryFollowsTheEntity()
    {
        var before = Content(GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml("mediator", "efcore-postgres", "clean-architecture", "Make: string"))), "ListByMakeResult.cs");
        var after = Content(GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml("mediator", "efcore-postgres", "clean-architecture", "Make: string, Mileage: int"))), "ListByMakeResult.cs");

        Assert.Contains("=> new(entity.Id, entity.Make);", before);
        Assert.Contains("=> new(entity.Id, entity.Make, entity.Mileage);", after);
    }

    [Fact]
    public void NoEntityClasses_NoFactory()
    {
        var files = GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml("mediator", "none", "clean-architecture", "Make: string")));

        Assert.DoesNotContain("From(", Content(files, "ListByMakeResult.cs"));
        Assert.EndsWith(");", Content(files, "ListByMakeResult.cs").TrimEnd());
    }
}
