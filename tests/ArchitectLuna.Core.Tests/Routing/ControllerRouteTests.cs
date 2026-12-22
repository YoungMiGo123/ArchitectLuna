using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using Xunit;

namespace ArchitectLuna.Core.Tests;

/// <summary>
/// Controllers style: one controller per route group; each action's template is its Minimal API
/// route made relative to the controller's base route, so both styles share URLs.
/// </summary>
public sealed class ControllerRouteTests
{
    private static FeatureModel Feature(string name, string? module = null) => new()
    {
        Name = name,
        Module = module,
        Entities = { new EntityModel { Name = "Invoice" }, new EntityModel { Name = "LineItem" } },
    };

    [Theory]
    [InlineData("Invoices", null, "Invoice", "InvoicesController", "api/[controller]", "/api/invoices")]
    [InlineData("PurchaseOrders", null, null, "PurchaseOrdersController", "api/[controller]", "/api/purchase-orders")]
    [InlineData("Invoices", null, "LineItem", "LineItemsController", "api/invoices/[controller]", "/api/invoices/line-items")]
    [InlineData("Invoices", "Billing", "LineItem", "LineItemsController", "api/billing/invoices/[controller]", "/api/billing/invoices/line-items")]
    public void Controller_IsNamedAndRoutedAfterItsRouteGroup(string featureName, string? module, string? entity, string controllerName, string template, string baseRoute)
    {
        var feature = Feature(featureName, module);

        Assert.Equal(controllerName, RouteInference.ControllerName(feature, entity));
        Assert.Equal(template, RouteInference.ControllerRouteTemplate(feature, entity));
        Assert.Equal(baseRoute, RouteInference.ControllerBaseRoute(feature, entity));
    }

    [Theory]
    [InlineData("Invoice", "/api/invoices", "")]
    [InlineData("Invoice", "/api/invoices/", "")]
    [InlineData("Invoice", "/api/invoices/{id}", "{id}")]
    [InlineData("LineItem", "/api/invoices/line-items/{id}", "{id}")]
    [InlineData(null, "/api/invoices/{id}/void-invoice", "{id}/void-invoice")]
    [InlineData(null, "/api/invoices-archive", "/api/invoices-archive")]
    [InlineData(null, "api/imports/orders", "/api/imports/orders")]
    public void ActionRoute_IsRelativeToTheController_OrAbsoluteOutsideIt(string? entity, string route, string expected) =>
        Assert.Equal(expected, RouteInference.ActionRoute(Feature("Invoices"), entity, route));
}
