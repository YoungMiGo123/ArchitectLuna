using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>docs/plans/017, gap 13 (story 9.10): renamedFrom on an entity makes a rename, not a removal plus an addition.</summary>
public sealed class EntityRenameTests
{
    private const string Before = """
        solution: Shop
        features:
          - name: Customers
            entities:
              - name: Customer
                fields: [Name: string, Email: string]
          - name: Vehicles
            entities:
              - name: Vehicle
                fields: [{ name: CustomerId, type: Guid, references: Customer }, Registration: string]
            queries:
              - { name: FindOwner, params: [VehicleId: Guid], returns: Customer, route: "/api/vehicles/{vehicleId}/owner" }
        """;

    private const string After = """
        solution: Shop
        features:
          - name: Customers
            entities:
              - name: Client
                renamedFrom: Customer
                fields: [Name: string, Email: string]
          - name: Vehicles
            entities:
              - name: Vehicle
                fields: [{ name: CustomerId, type: Guid, references: Client }, Registration: string]
            queries:
              - { name: FindOwner, params: [VehicleId: Guid], returns: Client, route: "/api/vehicles/{vehicleId}/owner" }
        """;

    private static SpecBuildResult Build(string yaml) =>
        SpecModelBuilder.Build(SpecTestData.Load(yaml), PersistenceProvider.EfCorePostgres);

    private static ArchitectModel Model(string yaml) => Build(yaml).Model!;

    [Fact]
    public void Rename_IsNotARemoval_AndLinksThatFollowItAreNotChanges()
    {
        var diff = SpecDiff.Compare(Model(Before), Model(After));

        Assert.Equal(new[] { "entity Customers.Customer -> Client" }, diff.Renamed);
        Assert.Empty(diff.Removed);
        Assert.Empty(diff.Added);
        Assert.Empty(diff.Changed);
        Assert.Empty(diff.RenameErrors);
        Assert.False(diff.IsEmpty);
    }

    [Fact]
    public void Rename_WithAFieldChange_ListsBoth()
    {
        var after = After.Replace("fields: [Name: string, Email: string]", "fields: [Name: string, Email: string, { name: Mobile, type: string?, renamedFrom: Phone }, Notes: string?]");
        var before = Before.Replace("fields: [Name: string, Email: string]", "fields: [Name: string, Email: string, Phone: string?]");

        var diff = SpecDiff.Compare(Model(before), Model(after));

        Assert.Equal(new[] { "entity Customers.Customer -> Client", "field Customers.Client.Phone -> Mobile" }, diff.Renamed);
        Assert.Equal(new[] { "field Customers.Client.Notes" }, diff.Added);
        Assert.Empty(diff.Removed);
    }

    [Fact]
    public void AfterTheRename_RenamedFromIsHarmless()
    {
        Assert.True(SpecDiff.Compare(Model(After), Model(After)).IsEmpty);
        Assert.Empty(SpecDiff.EntityRenames(Model(After), Model(After)));
    }

    [Fact]
    public void EntityRenames_MapsOldToNew()
    {
        Assert.Equal("Client", SpecDiff.EntityRenames(Model(Before), Model(After))["Customer"]);
    }

    [Fact]
    public void RenamedFromAnEntityItDidntHave_IsAnError()
    {
        var diff = SpecDiff.Compare(Model(Before), Model(After.Replace("renamedFrom: Customer", "renamedFrom: Buyer")));

        var error = Assert.Single(diff.RenameErrors);
        Assert.Equal("entity 'Customers.Client' is renamedFrom 'Buyer', which isn't an entity of feature Customers. Entities: Customer.", error);
    }

    [Fact]
    public void RenamedFromAnotherFeature_IsAnError()
    {
        var after = After.Replace("renamedFrom: Customer", "renamedFrom: Vehicle")
            .Replace("- name: Vehicle\n", "- name: Truck\n")
            .Replace("references: Client", "references: Client");
        var before = Before;

        var diff = SpecDiff.Compare(Model(before), Model(after));

        Assert.Contains(diff.RenameErrors, e => e.Contains("which is in feature 'Vehicles'", StringComparison.Ordinal));
    }

    [Fact]
    public void OldNameStillAnEntity_IsAnInvalidModel()
    {
        var both = After.Replace("""
                  - name: Client
            """, """
                  - name: Customer
                    fields: [Name: string]
                  - name: Client
            """);

        var result = Build(both);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.StartsWith("entity 'Customers.Client' is renamedFrom 'Customer', which is still an entity.", StringComparison.Ordinal));
    }

    [Fact]
    public void ALinkToTheOldName_SaysWhatToWrite()
    {
        var result = Build(After.Replace("references: Client", "references: Customer"));

        Assert.Contains("entity 'Vehicles.Vehicle': field 'CustomerId' references 'Customer', but 'Customer' is not an entity in this spec. It was renamed to 'Client': write 'Client'.", result.Errors);
    }

    [Fact]
    public void AResultOfTheOldName_SaysWhatToWrite()
    {
        var result = Build(After.Replace("returns: Client", "returns: Customer"));

        Assert.Contains(result.Errors, e => e.EndsWith("returns 'Customer', but 'Customer' is not an entity in this spec. It was renamed to 'Client': write 'Client'.", StringComparison.Ordinal));
    }

    [Fact]
    public void LoaderAndWriter_KeepTheKey()
    {
        var spec = SpecTestData.Load(After);
        Assert.Equal("Customer", spec.Features[0].Entities[0].RenamedFrom);
        Assert.Equal("Customer", Model(After).Features[0].Entities[0].RenamedFrom);

        var written = SpecWriter.Write(spec);
        Assert.Contains("renamedFrom: Customer", written);
        Assert.Equal("Customer", SpecTestData.Load(written).Features[0].Entities[0].RenamedFrom);
    }
}
