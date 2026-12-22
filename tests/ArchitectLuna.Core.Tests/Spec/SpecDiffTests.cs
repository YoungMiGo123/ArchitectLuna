using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Story 1.4: what re-applying a changed spec adds, changes and removes.</summary>
public sealed class SpecDiffTests
{
    private const string Base = """
        solution: Shop
        features:
          - name: Orders
            entities:
              - name: Order
                fields: [Total: decimal, Note: string]
            commands:
              - name: Cancel
                kind: update
            queries:
              - name: Find
                params: [Code: string]
        """;

    private static ArchitectModel Model(string yaml) =>
        SpecModelBuilder.Build(SpecTestData.Load(yaml), PersistenceProvider.InMemory).Model!;

    [Fact]
    public void SameSpec_IsEmpty()
    {
        Assert.True(SpecDiff.Compare(Model(Base), Model(Base)).IsEmpty);
    }

    [Fact]
    public void ListsAddedRemovedAndChanged()
    {
        var changed = Base
            .Replace("fields: [Total: decimal, Note: string]", "fields: [Total: long, Placed: DateTime]")
            .Replace("params: [Code: string]", "params: [Code: string, Region: string]")
            .Replace("      - name: Cancel\n        kind: update\n", "")
            + "\n  - name: Customers\n    entities:\n      - name: Customer\n        fields: [Name: string]\n";

        var diff = SpecDiff.Compare(Model(Base), Model(changed));

        Assert.Equal(new[] { "field Orders.Order.Placed", "feature Customers" }, diff.Added);
        Assert.Equal(new[] { "field Orders.Order.Note", "command Orders.Cancel" }, diff.Removed);
        Assert.Equal(new[] { "field Orders.Order.Total: decimal -> long", "query Orders.Find" }, diff.Changed);
    }

    [Fact]
    public void RemovedFeature_IsListedOnce()
    {
        var diff = SpecDiff.Compare(Model(Base), Model("solution: Shop\n"));

        Assert.Equal(new[] { "feature Orders" }, diff.Removed);
    }

    [Fact]
    public void ApplyModeChange_IsAChange()
    {
        var diff = SpecDiff.Compare(Model(Base), Model(Base + "\ndatabase:\n  applyMode: on-startup\n"));

        Assert.Equal(new[] { "database.applyMode manual -> on-startup" }, diff.Changed);
    }
}
