using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Story 1.1: the spec file format and its error reporting.</summary>
public sealed class SpecLoaderTests
{
    [Fact]
    public void Load_ReadsEveryOptionAndElement()
    {
        var spec = SpecTestData.Load(SpecTestData.Billing);

        Assert.Equal("BillingService", spec.Solution);
        Assert.Equal("wolverine", spec.Adapter);
        Assert.Equal("efcore-postgres", spec.Persistence);
        Assert.Equal("vertical-slice", spec.Architecture);
        Assert.Equal("controllers", spec.ApiStyle);
        Assert.Equal("net10.0", spec.Framework);
        Assert.Equal("sln", spec.SolutionFormat);
        Assert.Equal("on-startup", spec.DatabaseApplyMode);

        var invoices = spec.Features[0];
        Assert.Equal("Invoices", invoices.Name);
        Assert.Equal(new[] { "Invoice", "LineItem" }, invoices.Entities.Select(e => e.Name));

        var invoice = invoices.Entities[0];
        Assert.Equal(new[] { "CustomerId:Guid", "AmountCents:long", "Currency:string" }, invoice.Fields.Select(f => $"{f.Name}:{f.Type}"));
        Assert.Equal(new[] { "GreaterThan(0)" }, invoice.Fields[1].Rules);

        var voidInvoice = Assert.Single(invoices.Commands);
        Assert.Equal("update", voidInvoice.Kind);
        Assert.Equal("/api/invoices/{id}/void", voidInvoice.Route);
        Assert.Equal("Reason", Assert.Single(voidInvoice.Fields).Name);

        var search = Assert.Single(invoices.Queries);
        Assert.Equal("CustomerId", Assert.Single(search.Params).Name);
        Assert.Null(search.Route);

        Assert.Equal(new[] { "EmailAddress()" }, spec.Features[1].Entities[0].Fields[1].Rules);
    }

    [Fact]
    public void Load_MinimalSpec_UsesNewApiDefaults()
    {
        var spec = SpecTestData.Load("solution: Shop\n");

        Assert.Equal("mediator", spec.Adapter);
        Assert.Equal("in-memory", spec.Persistence);
        Assert.Equal("clean-architecture", spec.Architecture);
        Assert.Equal("minimal-api", spec.ApiStyle);
        Assert.Equal("net10.0", spec.Framework);
        Assert.Equal("slnx", spec.SolutionFormat);
        Assert.Equal("manual", spec.DatabaseApplyMode);
        Assert.Empty(spec.Features);
    }

    [Fact]
    public void Load_ReportsEveryErrorWithPathAndLine()
    {
        const string yaml = """
            solution: Shop
            adaptor: mediatr
            persistence: mongo
            features:
              - name: Orders
                entities:
                  - name: Order
                    feilds:
                      - Total: decimal
                  - name: 9Lines
                commands:
                  - name: Cancel
                    kind: archive
            """;

        var result = SpecLoader.Load(yaml, SpecTestData.Vocabulary);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.StartsWith("spec (line 2): unknown key 'adaptor'"));
        Assert.Contains(result.Errors, e => e.StartsWith("spec.persistence (line 3): unknown value 'mongo'") && e.Contains("efcore-postgres"));
        Assert.Contains(result.Errors, e => e.StartsWith("features[0].entities[0] (line 8): unknown key 'feilds'"));
        Assert.Contains(result.Errors, e => e.StartsWith("features[0].entities[1].name (line 10): '9Lines' is not a valid C# name"));
        Assert.Contains(result.Errors, e => e.StartsWith("features[0].commands[0].kind (line 13): unknown value 'archive'"));
        Assert.Equal(5, result.Errors.Count);
    }

    [Fact]
    public void Load_MissingSolution_IsAnError()
    {
        var result = SpecLoader.Load("adapter: mediatr\n", SpecTestData.Vocabulary);

        Assert.Contains(result.Errors, e => e.Contains("'solution' is required"));
    }

    [Theory]
    [InlineData("- Total")]
    [InlineData("- Total:")]
    [InlineData("- name: Total")]
    public void Load_BadField_IsAnError(string field)
    {
        var yaml = $"""
            solution: Shop
            features:
              - name: Orders
                entities:
                  - name: Order
                    fields:
                      {field}
            """;

        var result = SpecLoader.Load(yaml, SpecTestData.Vocabulary);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.StartsWith("features[0].entities[0].fields[0]"));
    }

    [Fact]
    public void Load_QueryParamsRejectRules()
    {
        const string yaml = """
            solution: Shop
            features:
              - name: Orders
                queries:
                  - name: Find
                    params:
                      - name: Code
                        type: string
                        rules: [NotEmpty()]
            """;

        var result = SpecLoader.Load(yaml, SpecTestData.Vocabulary);

        Assert.Contains(result.Errors, e => e.Contains("unknown key 'rules'"));
    }

    [Fact]
    public void Load_InvalidYaml_ReportsLine()
    {
        var result = SpecLoader.Load("solution: Shop\nfeatures: [\n", SpecTestData.Vocabulary);

        var error = Assert.Single(result.Errors);
        Assert.Contains("not valid YAML", error);
    }
}
