using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>docs/plans/017, gaps 3 and 4: plan and apply say what a schema change does to rows that already exist.</summary>
public sealed class SchemaChangeWarningTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("architect-luna-rows").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Yaml(string persistence, string customerFields) => $$"""
        solution: Shop
        persistence: {{persistence}}
        features:
          - name: Customers
            entities:
              - name: Customer
                fields: [{{customerFields}}]
          - name: Teams
            entities:
              - name: Team
                fields: [Name: string]
        """;

    private SpecApplier.Assessment Assess(string persistence, string before, string after)
    {
        var root = Path.Combine(_folder, "Shop");
        Directory.CreateDirectory(Path.Combine(root, ".architect"));
        ModelSerializer.Save(Path.Combine(root, ".architect", "model.yaml"), GenerationTestHarness.ModelFrom(Yaml(persistence, before)));
        var spec = Path.Combine(_folder, "spec.yaml");
        File.WriteAllText(spec, Yaml(persistence, after));
        return SpecApplier.Assess(spec, null, allowRemovals: false);
    }

    [Fact]
    public void RequiredColumnsOnExistingRows_AreNamed()
    {
        var a = Assess("efcore-postgres", "Name: string, Phone: string?",
            "Name: string, Phone: string, Age: int, { name: Tier, type: string, default: Basic }, Nickname: string?, { name: TeamId, type: Guid, references: Team }");
        var warnings = a.Warnings.Where(w => w.Code == CliErrorCodes.ExistingRowsFilled).Select(w => w.Message).ToList();

        Assert.Equal(0, a.ExitCode);
        Assert.Equal(3, warnings.Count);
        Assert.Contains(warnings, w => w.StartsWith("field Customers.Customer.Phone was optional and is now required: rows that already exist get '' (an empty string) where it was empty.", StringComparison.Ordinal));
        Assert.Contains(warnings, w => w.StartsWith("field Customers.Customer.Age is a new required field: rows that already exist get 0.", StringComparison.Ordinal));
        Assert.Contains(warnings, w => w.StartsWith("field Customers.Customer.TeamId is a new required field: the migration fails if Customer already has rows", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("marten")]
    [InlineData("in-memory")]
    public void OnlyEfCore_Warns(string persistence) =>
        Assert.DoesNotContain(Assess(persistence, "Name: string", "Name: string, Age: int").Warnings, w => w.Code == CliErrorCodes.ExistingRowsFilled);

    [Fact]
    public void Rename_NeedsNoFlag()
    {
        var a = Assess("efcore-postgres", "Name: string, Phone: string?", "Name: string, { name: Mobile, type: string?, renamedFrom: Phone }");

        Assert.Equal(0, a.ExitCode);
        Assert.Equal(new[] { "field Customers.Customer.Phone -> Mobile" }, a.Diff!.Renamed);
        Assert.Empty(a.Diff.Removed);
    }

    [Fact]
    public void BadRename_IsAnInvalidSpec_WithItsLine()
    {
        var a = Assess("efcore-postgres", "Name: string, Phone: string?", "Name: string, { name: Mobile, type: string, renamedFrom: Phone }");

        Assert.Equal(1, a.ExitCode);
        var error = Assert.Single(a.Errors);
        Assert.Contains("changes its type or default", error.Message);
        Assert.Equal(7, error.Line);
    }

    [Fact]
    public void ShorterColumns_AreNamed()
    {
        var a = Assess("efcore-postgres",
            "{ name: Name, type: string, rules: [MaximumLength(200)] }, Code: string, Notes: string?, Wide: string",
            "{ name: Name, type: string, rules: [MaximumLength(100)] }, { name: Code, type: string, rules: [MaximumLength(10)] }, { name: Notes, type: string?, rules: [MaximumLength(500)] }, { name: Wide, type: string, rules: [MaximumLength(300)] }");
        var warnings = a.Warnings.Where(w => w.Code == CliErrorCodes.ColumnShortened).Select(w => w.Message).ToList();

        Assert.Equal(0, a.ExitCode);
        Assert.Equal(4, warnings.Count);
        Assert.Contains(warnings, w => w.StartsWith("field Customers.Customer.Name goes from a maximum length of 200 to 100: the migration sizes its column to 100 and fails if a stored value is longer.", StringComparison.Ordinal));
        Assert.Contains(warnings, w => w.StartsWith("field Customers.Customer.Code gets a maximum length of 10:", StringComparison.Ordinal));
    }

    [Fact]
    public void ALongerColumn_IsNoWarning() =>
        Assert.DoesNotContain(
            Assess("efcore-postgres", "{ name: Name, type: string, rules: [MaximumLength(100)] }", "{ name: Name, type: string, rules: [MaximumLength(200)] }").Warnings,
            w => w.Code == CliErrorCodes.ColumnShortened);

    [Fact]
    public void EntityRename_NeedsNoFlag_AndKeepsItsWarnings()
    {
        var root = Path.Combine(_folder, "Shop");
        Directory.CreateDirectory(Path.Combine(root, ".architect"));
        ModelSerializer.Save(Path.Combine(root, ".architect", "model.yaml"), GenerationTestHarness.ModelFrom(Yaml("efcore-postgres", "Name: string, Phone: string?")));
        var spec = Path.Combine(_folder, "renamed.yaml");
        File.WriteAllText(spec, Yaml("efcore-postgres", "Name: string, Phone: string").Replace("- name: Customer\n", "- name: Client\n        renamedFrom: Customer\n"));

        var renamed = SpecApplier.Assess(spec, null, allowRemovals: false);

        Assert.Equal(0, renamed.ExitCode);
        Assert.Equal(new[] { "entity Customers.Customer -> Client" }, renamed.Diff!.Renamed);
        Assert.Empty(renamed.Diff.Removed);
        Assert.Contains(renamed.Warnings, w => w.Code == CliErrorCodes.ExistingRowsFilled && w.Message.StartsWith("field Customers.Client.Phone was optional", StringComparison.Ordinal));
    }

    [Fact]
    public void BadEntityRename_IsAnInvalidSpec_WithItsLine()
    {
        var root = Path.Combine(_folder, "Shop");
        Directory.CreateDirectory(Path.Combine(root, ".architect"));
        ModelSerializer.Save(Path.Combine(root, ".architect", "model.yaml"), GenerationTestHarness.ModelFrom(Yaml("efcore-postgres", "Name: string")));
        var spec = Path.Combine(_folder, "renamed.yaml");
        File.WriteAllText(spec, Yaml("efcore-postgres", "Name: string").Replace("- name: Customer\n", "- name: Client\n        renamedFrom: Buyer\n"));

        var a = SpecApplier.Assess(spec, null, allowRemovals: false);

        Assert.Equal(1, a.ExitCode);
        var error = Assert.Single(a.Errors);
        Assert.Contains("is renamedFrom 'Buyer', which isn't an entity of feature Customers", error.Message);
        Assert.Equal(7, error.Line);
    }
}
