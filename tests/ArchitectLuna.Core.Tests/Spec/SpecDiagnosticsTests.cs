using System.Text.Json.Nodes;
using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Story 2.2: structured diagnostics (code, line, column, suggestion) and the schema's single source.</summary>
public sealed class SpecDiagnosticsTests
{
    [Fact]
    public void UnknownKeysAndValues_CarryCodeLineColumnAndSuggestion()
    {
        const string yaml = """
            solution: Shop
            adaptor: mediator
            persistence: inmemory
            architecture: hexagonal
            features:
              - name: Orders
                entities:
                  - name: Order
                    feilds: [Total: decimal]
            """;

        var result = SpecLoader.Load(yaml, SpecTestData.Vocabulary);

        Assert.False(result.Success);
        var adaptor = Assert.Single(result.Diagnostics, d => d.Message.StartsWith("unknown key 'adaptor'"));
        Assert.Equal((SpecErrorCodes.UnknownKey, "spec", 2, 1, "adapter"), (adaptor.Code, adaptor.Path, adaptor.Line, adaptor.Column, adaptor.Suggestion));
        Assert.EndsWith("Did you mean 'adapter'?", adaptor.ToString());

        var persistence = Assert.Single(result.Diagnostics, d => d.Path == "spec.persistence");
        Assert.Equal((SpecErrorCodes.InvalidValue, 3, 14, "in-memory"), (persistence.Code, persistence.Line, persistence.Column, persistence.Suggestion));

        var architecture = Assert.Single(result.Diagnostics, d => d.Path == "spec.architecture");
        Assert.Null(architecture.Suggestion); // nothing close: no guess

        var feilds = Assert.Single(result.Diagnostics, d => d.Message.StartsWith("unknown key 'feilds'"));
        Assert.Equal(("features[0].entities[0]", 9, 9, "fields"), (feilds.Path, feilds.Line, feilds.Column, feilds.Suggestion));
    }

    [Fact]
    public void YamlErrors_RetiredValues_AndShapes_HaveTheirOwnCodes()
    {
        Assert.Equal(SpecErrorCodes.YamlSyntax, Assert.Single(SpecLoader.Load("solution: [unclosed", SpecTestData.Vocabulary).Diagnostics).Code);
        Assert.Equal(SpecErrorCodes.NotAMapping, Assert.Single(SpecLoader.Load("- a list", SpecTestData.Vocabulary).Diagnostics).Code);
        Assert.Equal(SpecErrorCodes.Required, Assert.Single(SpecLoader.Load("adapter: mediator", SpecTestData.Vocabulary).Diagnostics).Code);
        Assert.Equal(SpecErrorCodes.WrongShape, Assert.Single(SpecLoader.Load("solution: Shop\nfeatures: Orders", SpecTestData.Vocabulary).Diagnostics).Code);
        Assert.Equal(SpecErrorCodes.InvalidName, Assert.Single(SpecLoader.Load("solution: 9Shop", SpecTestData.Vocabulary).Diagnostics).Code);

        var retiredVocabulary = SpecTestData.Vocabulary with
        {
            Adapter = new SpecOption(new[] { "mediator", "wolverine" }, "mediator", new Dictionary<string, string> { ["mediatr"] = "MediatR was replaced by 'mediator'." }),
        };
        var retired = Assert.Single(SpecLoader.Load("solution: Shop\nadapter: mediatr", retiredVocabulary).Diagnostics);
        Assert.Equal(SpecErrorCodes.RetiredValue, retired.Code);
        Assert.Contains("replaced by 'mediator'", retired.Message);
    }

    [Theory]
    [InlineData("feilds", "fields")]
    [InlineData("comands", "commands")]
    [InlineData("Persistence", "persistence")]
    [InlineData("zzz", null)]
    public void Suggestions_FindCloseMatchesOnly(string typo, string? expected) =>
        Assert.Equal(expected, SpecSuggestions.Closest(typo, new[] { "fields", "commands", "persistence", "name" }));

    [Fact]
    public void Schema_IsBuiltFromTheSameKeysTheLoaderAccepts()
    {
        var schema = JsonNode.Parse(SpecSchema.Build(SpecTestData.Vocabulary))!.AsObject();
        IEnumerable<string> Keys(JsonNode node) => node["properties"]!.AsObject().Select(p => p.Key);
        var defs = schema["$defs"]!;

        Assert.Equal(SpecDefinition.Names(SpecDefinition.Root), Keys(schema));
        Assert.Equal(SpecDefinition.Names(SpecDefinition.Database), Keys(schema["properties"]!["database"]!));
        Assert.Equal(SpecDefinition.Names(SpecDefinition.Feature), Keys(defs["feature"]!));
        Assert.Equal(SpecDefinition.Names(SpecDefinition.Entity), Keys(defs["entity"]!));
        Assert.Equal(SpecDefinition.Names(SpecDefinition.Command), Keys(defs["command"]!));
        Assert.Equal(SpecDefinition.Names(SpecDefinition.Query), Keys(defs["query"]!));
        Assert.Equal(SpecDefinition.Names(SpecDefinition.Field), Keys(defs["field"]!["anyOf"]![2]!));
        Assert.Equal(SpecDefinition.Names(SpecDefinition.Param), Keys(defs["param"]!["anyOf"]![2]!));

        // Option values and defaults come from the vocabulary.
        var persistence = schema["properties"]!["persistence"]!;
        Assert.Equal(SpecTestData.Vocabulary.Persistence.Allowed, persistence["enum"]!.AsArray().Select(v => v!.GetValue<string>()));
        Assert.Equal("in-memory", persistence["default"]!.GetValue<string>());
        Assert.Equal(new[] { "solution" }, schema["required"]!.AsArray().Select(v => v!.GetValue<string>()));
        Assert.All(SpecDefinition.Root, key => Assert.False(string.IsNullOrWhiteSpace(schema["properties"]![key.Name]!["description"]?.GetValue<string>())));
    }

    [Fact]
    public void EndpointList_ShowsTheRoutesBothAdaptersGenerate()
    {
        var spec = SpecTestData.Load(SpecTestData.Billing);
        var model = SpecModelBuilder.Build(spec, ArchitectLuna.Core.Model.PersistenceProvider.EfCorePostgres).Model!;

        var endpoints = EndpointList.From(model).Select(e => $"{e.Method} {e.Route} {e.Operation}").ToList();

        Assert.Contains("POST /api/v1/invoices CreateInvoice", endpoints);
        Assert.Contains("GET /api/v1/invoices/{id} GetInvoiceById", endpoints);
        Assert.Contains("POST /api/v1/invoices/line-items CreateLineItem", endpoints);
        Assert.Contains("PUT /api/v1/invoices/{id}/void VoidInvoice", endpoints);
        Assert.Contains("GET /api/v1/customers GetAllCustomers", endpoints);
        Assert.True(endpoints.IndexOf("GET /api/v1/invoices GetAllInvoices") < endpoints.IndexOf("POST /api/v1/invoices CreateInvoice"), "GET sorts before POST on one route");
        Assert.True(endpoints.FindIndex(e => e.Contains("/api/v1/customers")) > endpoints.FindLastIndex(e => e.Contains("/api/v1/invoices")), "features stay in spec order");
    }
}
