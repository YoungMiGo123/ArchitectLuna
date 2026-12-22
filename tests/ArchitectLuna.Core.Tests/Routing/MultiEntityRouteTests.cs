using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using ArchitectLuna.Core.Validation;
using Xunit;

namespace ArchitectLuna.Core.Tests;

/// <summary>
/// Two entities in one feature used to get identical CRUD routes (both POST /api/invoices), which
/// compiled but threw AmbiguousMatchException at runtime. The first entity keeps the feature
/// route; later entities nest under it; hand-authored operations in an entity feature carry their
/// own name; and anything that still clashes is a model validation error, not a runtime crash.
/// </summary>
public sealed class MultiEntityRouteTests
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

    private static ArchitectModel ModelWith(FeatureModel feature) => new()
    {
        SolutionName = "Billing",
        Namespace = "Billing",
        Adapter = "mediator",
        Layout = SolutionLayout.CleanArchitecture,
        Features = new List<FeatureModel> { feature },
    };

    [Fact]
    public void FirstEntity_KeepsTheFeatureRoute()
    {
        var feature = InvoicesWithLineItems();

        Assert.Equal("/api/invoices", RouteInference.CommandRoute(feature, feature.Commands.Single(c => c.Name == "CreateInvoice")));
        Assert.Equal("/api/invoices/{id}", RouteInference.CommandRoute(feature, feature.Commands.Single(c => c.Name == "UpdateInvoice")));
        Assert.Equal("/api/invoices/{id}", RouteInference.QueryRoute(feature, feature.Queries.Single(q => q.Name == "GetInvoiceById")));
        Assert.Equal("/api/invoices", RouteInference.QueryRoute(feature, feature.Queries.Single(q => q.Name == "GetAllInvoices")));
    }

    [Fact]
    public void LaterEntity_NestsUnderTheFeatureWithItsPlural()
    {
        var feature = InvoicesWithLineItems();

        Assert.Equal("/api/invoices/line-items", RouteInference.CommandRoute(feature, feature.Commands.Single(c => c.Name == "CreateLineItem")));
        Assert.Equal("/api/invoices/line-items/{id}", RouteInference.CommandRoute(feature, feature.Commands.Single(c => c.Name == "UpdateLineItem")));
        Assert.Equal("/api/invoices/line-items/{id}", RouteInference.CommandRoute(feature, feature.Commands.Single(c => c.Name == "DeleteLineItem")));
        Assert.Equal("/api/invoices/line-items/{id}", RouteInference.QueryRoute(feature, feature.Queries.Single(q => q.Name == "GetLineItemById")));
        Assert.Equal("/api/invoices/line-items", RouteInference.QueryRoute(feature, feature.Queries.Single(q => q.Name == "GetAllLineItems")));
    }

    [Fact]
    public void TwoEntitiesInOneFeature_HaveNoRouteClashes()
    {
        var result = ModelValidator.Validate(ModelWith(InvoicesWithLineItems()));

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void BespokeOperationsInAnEntityFeature_CarryTheirOwnName()
    {
        var feature = InvoicesWithLineItems();
        var voidInvoice = new CommandModel { Name = "VoidInvoice", Kind = CommandKind.Update };
        var submit = new CommandModel { Name = "SubmitInvoice", Kind = CommandKind.Create };
        var byCustomer = new QueryModel { Name = "GetInvoicesByCustomer", Params = new List<ParamModel> { new() { Name = "CustomerId", Type = "Guid" } } };
        feature.Commands.AddRange(new[] { voidInvoice, submit });
        feature.Queries.Add(byCustomer);

        Assert.Equal("/api/invoices/{id}/void-invoice", RouteInference.CommandRoute(feature, voidInvoice));
        Assert.Equal("/api/invoices/submit-invoice", RouteInference.CommandRoute(feature, submit));
        Assert.Equal("/api/invoices/get-invoices-by-customer/{customerId}", RouteInference.QueryRoute(feature, byCustomer));
        Assert.True(ModelValidator.Validate(ModelWith(feature)).IsValid);
    }

    [Fact]
    public void BespokeOperationsInAFeatureWithoutEntities_KeepThePlainFeatureRoute()
    {
        var feature = new FeatureModel { Name = "Reports" };
        var command = new CommandModel { Name = "RunReport", Kind = CommandKind.Create };

        Assert.Equal("/api/reports", RouteInference.CommandRoute(feature, command));
    }

    [Fact]
    public void ExplicitRoutesThatClash_AreAValidationError()
    {
        var feature = InvoicesWithLineItems();
        feature.Commands.Add(new CommandModel { Name = "ImportInvoice", Kind = CommandKind.Create, Route = "/api/invoices" });

        var result = ModelValidator.Validate(ModelWith(feature));

        Assert.False(result.IsValid);
        var error = Assert.Single(result.Errors);
        Assert.Contains("route clash", error);
        Assert.Contains("Invoices.CreateInvoice", error);
        Assert.Contains("Invoices.ImportInvoice", error);
    }

    [Fact]
    public void RouteParameterNames_DoNotHideAClash()
    {
        var feature = new FeatureModel { Name = "Orders" };
        feature.Queries.Add(new QueryModel { Name = "A", Route = "/api/orders/{id}" });
        feature.Queries.Add(new QueryModel { Name = "B", Route = "/api/Orders/{orderId}" });

        Assert.Single(RouteInference.FindCollisions(ModelWith(feature)));
    }
}
