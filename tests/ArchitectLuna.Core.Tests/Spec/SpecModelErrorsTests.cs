using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Plan 015, gap 20: a model error names the line it is about. That line carries <c># here</c> in each spec.</summary>
public sealed class SpecModelErrorsTests
{
    private const string Head = "solution: Shop\nfeatures:\n";

    [Theory]
    [InlineData("already exists", "  - name: Orders\n  - name: Orders # here")]
    [InlineData("already exists", "  - name: Orders\n    entities:\n      - name: Order\n      - name: Order # here")]
    [InlineData("exists in both", "  - name: Orders\n    entities:\n      - name: Order\n  - name: Sales\n    entities:\n      - name: Order # here")]
    [InlineData("more than once", "  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - Total: int\n          - Total: long # here")]
    [InlineData("remove field 'Id'", "  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - Total: int\n          - Id: Guid # here")]
    [InlineData("already comes from", "  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - CreatedAt: DateTime # here")]
    [InlineData("is readOnly", "  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - { name: Total, type: int, readOnly: true, rules: [NotNull()] } # here")]
    [InlineData("is not an entity", "  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - name: CustomerId\n            type: Guid\n            references: Customer # here")]
    [InlineData("must be Guid", "  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - name: ParentId\n            type: int # here\n            references: Order")]
    [InlineData("already exists", "  - name: Orders\n    entities:\n      - name: Order\n      - name: Order2\n    commands:\n      - name: CreateOrder # here")]
    [InlineData("already exists", "  - name: Orders\n    commands:\n      - name: Ship\n        route: /api/a\n      - name: Ship # here")]
    [InlineData("duplicate field 'At'", "  - name: Orders\n    commands:\n      - name: Ship\n        fields:\n          - At: DateOnly\n          - At: DateTime # here")]
    [InlineData("delete command", "  - name: Orders\n    commands:\n      - name: Drop\n        kind: delete\n        fields:\n          - Why: string # here")]
    [InlineData("duplicate param 'Day'", "  - name: Orders\n    queries:\n      - name: Late\n        params:\n          - Day: DateOnly\n          - Day: DateOnly # here")]
    [InlineData("returns 'Nothing'", "  - name: Orders\n    queries:\n      - name: Late\n        returns: Nothing # here")]
    [InlineData("returns 'Day' more than once", "  - name: Orders\n    queries:\n      - name: Late\n        params: [Day: int]\n        returns:\n          - Day: DateOnly\n          - Day: DateOnly # here")]
    [InlineData("must say what it returns", "  - name: Orders\n    queries:\n      - name: Late # here\n        collection: true")]
    [InlineData("Page and PageSize", "  - name: Orders\n    entities: [{ name: Order }]\n    queries:\n      - name: Late\n        returns: Order\n        paged: true\n        params:\n          - Page: int # here")]
    [InlineData("route clash", "  - name: Orders\n    commands:\n      - name: Ship\n        route: /api/x\n      - name: Send\n        route: /api/x # here")]
    [InlineData("route clash", "  - name: Orders\n    commands:\n      - name: Ship\n        route: /api/v1/orders # here\n    entities:\n      - name: Order")]
    [InlineData("noOverlap.from 'Start' is not one", "  - name: Bookings\n    entities:\n      - name: Booking\n        noOverlap:\n          from: Start # here\n          to: End\n        fields:\n          - Begin: DateOnly\n          - End: DateOnly")]
    [InlineData("give both the same type", "  - name: Bookings\n    entities:\n      - name: Booking\n        noOverlap:\n          from: Start\n          to: End # here\n        fields:\n          - Start: DateOnly\n          - End: DateTime")]
    [InlineData("must be required", "  - name: Bookings\n    entities:\n      - name: Booking\n        noOverlap: { from: Start, to: End } # here\n        fields:\n          - Start: DateOnly?\n          - End: DateOnly")]
    public void EveryModelError_HasTheLineItIsAbout(string expected, string features)
    {
        var yaml = Head + features;
        var error = Assert.Single(Errors(SpecLoader.Load(yaml, SpecTestData.Vocabulary)), d => d.Message.Contains(expected));

        Assert.Equal(SpecErrorCodes.ModelInvalid, error.Code);
        Assert.NotNull(error.Path);
        Assert.NotNull(error.Column);
        Assert.Equal(yaml.Split('\n').ToList().FindIndex(l => l.EndsWith("# here")) + 1, error.Line);
    }

    [Fact]
    public void InASplitSpec_ThePathNamesTheFile()
    {
        var folder = Directory.CreateTempSubdirectory("architect-luna-split").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "shop.yaml"), "solution: Shop\ninclude: [features]\n");
            Directory.CreateDirectory(Path.Combine(folder, "features"));
            File.WriteAllText(Path.Combine(folder, "features", "orders.yaml"), "name: Orders\nentities:\n  - name: Order\n");
            File.WriteAllText(Path.Combine(folder, "features", "sales.yaml"), "name: Sales\n\nentities:\n  - name: Order\n");

            var error = Assert.Single(Errors(SpecLoader.LoadFile(Path.Combine(folder, "shop.yaml"), SpecTestData.Vocabulary)));
            Assert.Equal(("features/sales.yaml.entities[0]", 4, 5), (error.Path, error.Line, error.Column));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static IReadOnlyList<SpecDiagnostic> Errors(SpecLoadResult loaded)
    {
        Assert.True(loaded.Success, string.Join("\n", loaded.Errors));
        return SpecModelErrors.Locate(SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.InMemory).Errors, loaded.Spec!, loaded.Source);
    }
}
