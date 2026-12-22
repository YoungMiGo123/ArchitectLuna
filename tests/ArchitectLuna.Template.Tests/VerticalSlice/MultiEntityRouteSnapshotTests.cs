using System.Text.RegularExpressions;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// Two entities in one feature must produce distinct HTTP routes in the generated endpoints for
/// both adapters (they used to share POST/GET /api/invoices and crash at runtime with
/// AmbiguousMatchException).
/// </summary>
public sealed class MultiEntityRouteSnapshotTests
{
    private static FeatureModel InvoicesWithLineItems()
    {
        var feature = new FeatureModel { Name = "Invoices" };
        foreach (var name in new[] { "Invoice", "LineItem" })
        {
            var entity = new EntityModel { Name = name, Fields = new List<FieldModel> { new() { Name = "Description", Type = "string" } } };
            feature.Entities.Add(entity);
            var (commands, queries) = CrudSynthesizer.SynthesizeCrud(entity);
            feature.Commands.AddRange(commands);
            feature.Queries.AddRange(queries);
        }

        return feature;
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void EveryMappedEndpoint_HasAUniqueMethodAndRoute(string adapter)
    {
        var files = GenerationTestHarness.GenerateFeature(
            GenerationTestHarness.VerticalSliceContext(), adapter, "in-memory", InvoicesWithLineItems());

        var mappings = files
            .Where(f => f.RelativePath.EndsWith("Endpoint.cs", StringComparison.Ordinal))
            .SelectMany(f => Regex.Matches(f.Content, @"app\.Map(?<verb>Get|Post|Put|Delete)\(""(?<route>[^""]+)""").Cast<Match>())
            .Select(m => $"{m.Groups["verb"].Value.ToUpperInvariant()} {m.Groups["route"].Value}")
            .ToList();

        Assert.Equal(10, mappings.Count);
        Assert.Equal(mappings.Count, mappings.Distinct().Count());
        Assert.Contains("POST /api/invoices", mappings);
        Assert.Contains("POST /api/invoices/line-items", mappings);
        Assert.Contains("GET /api/invoices/line-items/{id}", mappings);
    }
}
