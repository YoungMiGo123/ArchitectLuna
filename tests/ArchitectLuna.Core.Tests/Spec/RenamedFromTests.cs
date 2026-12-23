using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>docs/plans/017, gap 3: renamedFrom makes a rename, not a removal plus an addition.</summary>
public sealed class RenamedFromTests
{
    private const string Before = """
        solution: Shop
        features:
          - name: Customers
            entities:
              - name: Customer
                fields: [Name: string, Phone: string?]
        """;

    private static ArchitectModel Model(string yaml) =>
        SpecModelBuilder.Build(SpecTestData.Load(yaml), PersistenceProvider.EfCorePostgres).Model!;

    private static string After(string field) => Before.Replace("Phone: string?", field);

    [Fact]
    public void Rename_IsNotARemoval()
    {
        var diff = SpecDiff.Compare(Model(Before), Model(After("{ name: Mobile, type: string?, renamedFrom: Phone, index: true }")));

        Assert.Equal(new[] { "field Customers.Customer.Phone -> Mobile" }, diff.Renamed);
        Assert.Empty(diff.Removed);
        Assert.Empty(diff.Added);
        Assert.Equal(new[] { "field Customers.Customer.Mobile: string? -> string? index" }, diff.Changed);
        Assert.Empty(diff.RenameErrors);
        Assert.False(diff.IsEmpty);
    }

    [Fact]
    public void AfterTheRename_RenamedFromIsHarmless()
    {
        var renamed = After("{ name: Mobile, type: string?, renamedFrom: Phone }");

        Assert.True(SpecDiff.Compare(Model(renamed), Model(renamed)).IsEmpty);
    }

    [Theory]
    [InlineData("{ name: Mobile, type: string, renamedFrom: Phone }", "changes its type or default")]
    [InlineData("{ name: Mobile, type: string?, renamedFrom: Fax }", "isn't a field of Customer")]
    [InlineData("Phone: string?, { name: Mobile, type: string?, renamedFrom: Phone }", "which is still a field")]
    public void BadRenames_AreErrors(string field, string message)
    {
        var diff = SpecDiff.Compare(Model(Before), Model(After(field)));

        Assert.Contains(message, Assert.Single(diff.RenameErrors));
        Assert.StartsWith("entity 'Customers.Customer': field 'Mobile'", diff.RenameErrors[0]);
    }

    [Fact]
    public void LoaderReadsTheKeys()
    {
        var field = SpecTestData.Load(After("{ name: Mobile, type: string?, renamedFrom: Phone, index: true }")).Features[0].Entities[0].Fields[1];

        Assert.Equal("Phone", field.RenamedFrom);
        Assert.True(field.Index);
    }
}
