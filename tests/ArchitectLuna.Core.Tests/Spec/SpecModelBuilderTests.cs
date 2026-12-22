using ArchitectLuna.Core.Editing;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Story 1.2: a spec becomes exactly the model the `add` commands would build.</summary>
public sealed class SpecModelBuilderTests
{
    [Fact]
    public void Build_MapsOptionsAndSynthesizesCrud()
    {
        var result = SpecModelBuilder.Build(SpecTestData.Load(SpecTestData.Billing), PersistenceProvider.EfCorePostgres);

        Assert.True(result.Success, string.Join("\n", result.Errors));
        var model = result.Model!;
        Assert.Equal("BillingService", model.SolutionName);
        Assert.Equal("BillingService", model.Namespace);
        Assert.Equal("wolverine", model.Adapter);
        Assert.Equal(PersistenceProvider.EfCorePostgres, model.Persistence);
        Assert.Equal(SolutionLayout.VerticalSlice, model.Layout);
        Assert.Equal(ApiStyle.Controllers, model.ApiStyle);
        Assert.Equal(DatabaseApplyMode.OnStartup, model.Database.ApplyMode);

        var invoices = model.Features.Single(f => f.Name == "Invoices");
        Assert.Equal(
            new[] { "CreateInvoice", "UpdateInvoice", "DeleteInvoice", "CreateLineItem", "UpdateLineItem", "DeleteLineItem", "VoidInvoice" },
            invoices.Commands.Select(c => c.Name));
        Assert.Equal(
            new[] { "GetInvoiceById", "GetAllInvoices", "GetLineItemById", "GetAllLineItems", "SearchInvoices" },
            invoices.Queries.Select(q => q.Name));

        var voidInvoice = invoices.Commands.Single(c => c.Name == "VoidInvoice");
        Assert.Equal(CommandKind.Update, voidInvoice.Kind);
        Assert.Equal("/api/invoices/{id}/void", voidInvoice.Route);
        Assert.Equal(new[] { "Id", "Reason" }, voidInvoice.Fields.Select(f => f.Name));
        Assert.Null(voidInvoice.EntityName);
    }

    [Fact]
    public void Build_MatchesModelBuiltWithModelEditor()
    {
        var spec = SpecTestData.Load("""
            solution: Shop
            features:
              - name: Orders
                entities:
                  - name: Order
                    fields:
                      - name: Total
                        type: decimal
                        rules: [GreaterThan(0)]
            """);

        var fromSpec = SpecModelBuilder.Build(spec, PersistenceProvider.InMemory).Model!;

        var byHand = new ArchitectModel
        {
            SolutionName = "Shop",
            Namespace = "Shop",
            Adapter = "mediator",
            Persistence = PersistenceProvider.InMemory,
            Layout = SolutionLayout.CleanArchitecture,
            ApiVersion = 1,
            Features = new List<FeatureModel>(),
        };
        ModelEditor.AddFeature(byHand, "Orders");
        ModelEditor.AddEntity(byHand, "Orders", new EntityModel
        {
            Name = "Order",
            Fields = new List<FieldModel> { new() { Name = "Total", Type = "decimal", Rules = new List<string> { "GreaterThan(0)" } } },
        });

        Assert.Equal(ModelSerializer.Serialize(byHand), ModelSerializer.Serialize(fromSpec));
    }

    [Fact]
    public void Build_IsDeterministic()
    {
        var first = SpecModelBuilder.Build(SpecTestData.Load(SpecTestData.Billing), PersistenceProvider.EfCorePostgres).Model!;
        var second = SpecModelBuilder.Build(SpecTestData.Load(SpecTestData.Billing), PersistenceProvider.EfCorePostgres).Model!;

        Assert.Equal(ModelSerializer.Serialize(first), ModelSerializer.Serialize(second));
    }

    [Fact]
    public void Build_ReportsEditorAndValidatorErrors()
    {
        var spec = SpecTestData.Load("""
            solution: Shop
            features:
              - name: Orders
                entities:
                  - name: Order
                    fields: [Total: decimal, Total: int]
                commands:
                  - name: Purge
                    kind: delete
                    fields: [Reason: string]
              - name: Orders
            """);

        var result = SpecModelBuilder.Build(spec, PersistenceProvider.InMemory);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("field 'Total' is listed more than once"));
        Assert.Contains(result.Errors, e => e.StartsWith("command 'Orders.Purge'") && e.Contains("delete command takes no"));
        Assert.Contains(result.Errors, e => e.StartsWith("feature 'Orders'") && e.Contains("already exists"));
    }

    [Fact]
    public void Build_ReportsRouteClashes()
    {
        var spec = SpecTestData.Load("""
            solution: Shop
            features:
              - name: Orders
                commands:
                  - name: First
                    route: /api/orders/x
                  - name: Second
                    route: /api/orders/x
            """);

        var result = SpecModelBuilder.Build(spec, PersistenceProvider.InMemory);

        Assert.Contains(result.Errors, e => e.Contains("clash", StringComparison.OrdinalIgnoreCase));
    }
}
