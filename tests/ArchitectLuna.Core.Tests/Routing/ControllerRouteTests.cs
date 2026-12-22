using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using Xunit;

namespace ArchitectLuna.Core.Tests;

/// <summary>
/// Controllers style: one controller per feature under <c>api/[controller]</c>; each action's
/// template is its Minimal API route made relative to that prefix, so both styles share URLs.
/// </summary>
public sealed class ControllerRouteTests
{
    [Theory]
    [InlineData("Invoices", "Invoices", "/api/invoices")]
    [InlineData("PurchaseOrders", "PurchaseOrders", "/api/purchase-orders")]
    public void Controller_IsNamedAfterTheFeature_AndPrefixedWithItsKebabRoute(string featureName, string controllerName, string prefix)
    {
        var feature = new FeatureModel { Name = featureName };

        Assert.Equal(controllerName, RouteInference.ControllerName(feature));
        Assert.Equal(prefix, RouteInference.ControllerPrefix(feature));
    }

    [Theory]
    [InlineData("/api/invoices", "")]
    [InlineData("/api/invoices/{id}", "{id}")]
    [InlineData("/api/invoices/line-items/{id}", "line-items/{id}")]
    [InlineData("/api/invoices/{id}/void-invoice", "{id}/void-invoice")]
    [InlineData("/api/invoices-archive", "/api/invoices-archive")]
    [InlineData("/api/imports/orders", "/api/imports/orders")]
    public void ActionTemplate_IsRelativeToThePrefix_OrAbsoluteOutsideIt(string route, string expected)
    {
        var feature = new FeatureModel { Name = "Invoices" };

        Assert.Equal(expected, RouteInference.ControllerActionTemplate(feature, route));
    }
}
