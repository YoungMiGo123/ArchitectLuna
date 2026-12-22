using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.ProtectedRegions;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/014, gap 1: a bespoke handler can be written entirely inside its protected regions.</summary>
public sealed class BespokeHandlerTests
{
    private const string Open = "// <architect:region name=\"handler-body\">";

    [Theory]
    [MemberData(nameof(EntityBehaviourAndFactoryTests.Matrix), MemberType = typeof(EntityBehaviourAndFactoryTests))]
    public void Stub_GetsWhatACrudHandlerGets(string adapter, string persistence, bool clean)
    {
        var files = Generate(adapter, persistence, clean);
        var crud = Handler(files, "CreateInvoice");

        foreach (var name in new[] { "VoidInvoice", "FindInvoices" })
        {
            var stub = Handler(files, name);
            Assert.All(crud.Split('\n').Where(l => l.StartsWith("using ", StringComparison.Ordinal)), u => Assert.Contains(u, stub));
            Assert.Equal(crud.Contains("[NonTransactional]"), stub.Contains("[NonTransactional]"));

            // The opening line is inside the region: a region written before this existed may open its own.
            var opening = crud.Split('\n').Single(l => l.Contains(" var dbContext = ") || l.Contains(" var session = ") || l.Contains(" var store = ")).Trim();
            Assert.DoesNotContain(opening, stub[..stub.IndexOf(Open, StringComparison.Ordinal)]);
            Assert.Contains(opening, stub[stub.IndexOf(Open, StringComparison.Ordinal)..]);
            Assert.Contains("throw new NotImplementedException();", stub);
        }
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void WithoutPersistence_TheStubHasNoStorage(string adapter)
    {
        var stub = Handler(Generate(adapter, "none", clean: true), "VoidInvoice");

        Assert.DoesNotContain("Factory", stub);
        Assert.DoesNotContain(".Entities;", stub);
        Assert.Contains("throw new NotImplementedException();", stub);
    }

    [Theory]
    [InlineData("efcore-postgres", "Entities")]
    [InlineData("in-memory", "Entities")]
    [InlineData("marten", "Documents")]
    public void EntityNamespace_IsOnlyUsedWhenTheSolutionHasAnEntity(string persistence, string ns)
    {
        // A using for a namespace nothing declares doesn't compile.
        var lonely = new FeatureModel { Name = "Jobs", Commands = { new CommandModel { Name = "RunJob", Kind = CommandKind.Create, Fields = { new() { Name = "Kind", Type = "string" } } } } };
        var context = GenerationTestHarness.CleanArchitectureContext();
        Assert.DoesNotContain($"Domain.{ns};", Handler(GenerationTestHarness.GenerateFeature(context, "mediator", persistence, lonely), "RunJob"));

        var invoices = GenerationTestHarness.InvoiceFeature();
        context = context with { Entities = new[] { new EntityReference(invoices, invoices.Entities[0]) } };
        Assert.Contains($"Domain.{ns};", Handler(GenerationTestHarness.GenerateFeature(context, "mediator", persistence, lonely), "RunJob"));
    }

    [Theory]
    [MemberData(nameof(EntityBehaviourAndFactoryTests.Matrix), MemberType = typeof(EntityBehaviourAndFactoryTests))]
    public void HandWrittenBodyAndServices_SurviveRegeneration(string adapter, string persistence, bool clean)
    {
        var fresh = Handler(Generate(adapter, persistence, clean), "VoidInvoice");
        var first = ProtectedRegionMerger.MergeTracked(fresh, null, new Dictionary<string, string>());

        var edited = first.Content
            .Replace("throw new NotImplementedException();", "return Written(clock);")
            .Replace("// <architect:region name=\"services\">\n", "// <architect:region name=\"services\">\nTimeProvider clock,\n");
        Assert.Contains("TimeProvider clock,", edited);

        var again = ProtectedRegionMerger.MergeTracked(fresh, edited, first.RegionHashes);
        Assert.Equal(edited, again.Content);
        Assert.Empty(again.StaleRegions);
    }

    [Fact]
    public void ARegionThatAlreadyOpensItsOwnSession_IsLeftAlone()
    {
        const string body = "\n        await using var session = Own.OpenSession();\n        return null!;\n        ";
        var old = $"class H {{\n{Open}{body}// </architect:region>\n}}";
        var fresh = Handler(Generate("wolverine", "marten", clean: true), "VoidInvoice");

        var merged = ProtectedRegionMerger.MergeTracked(fresh, old, new Dictionary<string, string> { ["handler-body"] = "ws1:the-old-stub" }).Content;

        Assert.Contains(body, merged);
        Assert.Equal(1, merged.Split("var session =").Length - 1);
    }

    private static string Handler(IReadOnlyList<GeneratedFile> files, string operation) =>
        files.Single(f => f.RelativePath.EndsWith($"/{operation}Handler.cs", StringComparison.Ordinal)).Content.ReplaceLineEndings("\n");

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string persistence, bool clean)
    {
        var feature = GenerationTestHarness.InvoiceFeature();
        feature.Commands.Add(new CommandModel { Name = "VoidInvoice", Kind = CommandKind.Update, Fields = { new() { Name = "Id", Type = "Guid" }, new() { Name = "Reason", Type = "string" } } });
        feature.Queries.Add(new QueryModel { Name = "FindInvoices", Params = { new ParamModel { Name = "Text", Type = "string" } } });
        var context = clean ? GenerationTestHarness.CleanArchitectureContext() : GenerationTestHarness.VerticalSliceContext();
        return GenerationTestHarness.GenerateFeature(context with { MessagingIntegration = adapter == "wolverine" && persistence is not ("in-memory" or "none") }, adapter, persistence, feature);
    }
}
