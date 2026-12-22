using System.Text.RegularExpressions;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Validation;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/013: handlers take factories, entities implement behaviour interfaces, output is tidy.</summary>
public sealed class EntityBehaviourAndFactoryTests
{
    public static TheoryData<string, string, bool> Matrix()
    {
        var data = new TheoryData<string, string, bool>();
        foreach (var adapter in new[] { "mediator", "wolverine" })
        {
            foreach (var persistence in new[] { "in-memory", "efcore-postgres", "efcore-sqlserver", "marten" })
            {
                data.Add(adapter, persistence, true);
                data.Add(adapter, persistence, false);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void Handlers_TakeAFactory_AndOpenTheContextAboveTheProtectedRegion(string adapter, string persistence, bool clean)
    {
        var files = GenerationTestHarness.GenerateFeature(Context(clean), adapter, persistence, GenerationTestHarness.InvoiceFeature());
        var handler = files.Single(f => f.RelativePath.EndsWith("/CreateInvoiceHandler.cs", StringComparison.Ordinal)).Content;

        Assert.Matches(@"Factory(<BillingServiceDbContext>)? (_\w+Factory;|\w+Factory, CancellationToken)", handler);
        Assert.Matches(@"(?s)using? ?var (dbContext|session)|var store", handler);
        var opened = Regex.Match(handler, @"var (dbContext|session|store) = ").Index;
        Assert.InRange(opened, 1, handler.IndexOf("<architect:region", StringComparison.Ordinal));
        Assert.DoesNotMatch(@"(?<!<)\bI?BillingServiceDbContext [a-z_]", handler);
        Assert.DoesNotContain("IDocumentSession", handler);
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void GeneratedCode_NeverUsesThisDot_AndHasNoStrayBlankLines(string adapter, string persistence, bool clean)
    {
        foreach (var style in new[] { ApiStyle.MinimalApi, ApiStyle.Controllers })
        {
            var files = GenerationTestHarness.GenerateFeature(Context(clean), adapter, persistence, GenerationTestHarness.InvoiceFeature(), style);
            Assert.All(files.Where(f => f.RelativePath.EndsWith(".cs", StringComparison.Ordinal)), file =>
            {
                var content = file.Content.ReplaceLineEndings("\n");
                Assert.DoesNotContain("this.", content);
                Assert.False(content.StartsWith('\n'), $"{file.RelativePath} starts with a blank line");
                Assert.False(Regex.IsMatch(content, @"\n[ \t]*\n[ \t]*\n"), $"{file.RelativePath} has two blank lines in a row:\n{content}");
                Assert.False(Regex.IsMatch(content, @"\{\n[ \t]*\n|\n[ \t]*\n[ \t]*\}"), $"{file.RelativePath} has a blank line next to a brace:\n{content}");
            });
        }
    }

    [Fact]
    public void Entity_ImplementsOnlyTheBehavioursItLists()
    {
        Assert.Contains("Invoice : IEntity, IAudit, ICorrelation\n", EntityFor(null));
        Assert.Contains("Invoice : IEntity\n", EntityFor(new()));

        var all = EntityFor(new() { "softDelete", "audit", "correlation" });
        Assert.Contains("Invoice : IEntity, IAudit, ICorrelation, ISoftDelete\n", all);
        Assert.Contains("public bool IsDeleted { get; set; }", all);
    }

    [Fact]
    public void Validator_RefusesAFieldABehaviourAlreadyProvides_AndUnknownBehaviours()
    {
        Assert.Contains(Errors(null, "CreatedAt"), e => e.Contains("already comes from the 'audit' behaviour"));
        Assert.Empty(Errors(new() { "correlation" }, "CreatedAt"));
        Assert.Contains(Errors(new() { "nope" }, "Name"), e => e.Contains("'nope' is not a behaviour"));
    }

    [Fact]
    public void Behaviours_SurviveTheModelFileAndTheExportedSpec()
    {
        var model = Model(new() { "audit", "softDelete" }, "Name");
        var reloaded = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        Assert.Equal(new[] { "audit", "softDelete" }, reloaded.Features[0].Entities[0].Behaviours);

        var yaml = SpecWriter.Write(SpecExporter.Export(model, "in-memory", "net10.0", "slnx"));
        Assert.Contains("behaviours: [audit, softDelete]", yaml);

        var changed = SpecDiff.Compare(Model(null, "Name"), model).Changed;
        Assert.Contains("entity F.E behaviours: [audit, correlation] -> [audit, softDelete]", changed);
    }

    private static ArchitectLuna.Core.Generation.GenerationContext Context(bool clean) =>
        clean ? GenerationTestHarness.CleanArchitectureContext() : GenerationTestHarness.VerticalSliceContext();

    private static string EntityFor(List<string>? behaviours) =>
        ArchitectLuna.Core.Generation.EntityFiles.RenderClass(Context(true), "X.Entities", new EntityModel { Name = "Invoice", Behaviours = behaviours }).ReplaceLineEndings("\n");

    private static ArchitectModel Model(List<string>? behaviours, string field) => new()
    {
        SolutionName = "S",
        Namespace = "S",
        Adapter = "mediator",
        Layout = SolutionLayout.VerticalSlice,
        Features = new() { new() { Name = "F", Entities = { new() { Name = "E", Behaviours = behaviours, Fields = { new() { Name = field, Type = "string" } } } } } },
    };

    private static IReadOnlyList<string> Errors(List<string>? behaviours, string field) =>
        ModelValidator.Validate(Model(behaviours, field)).Errors;
}
