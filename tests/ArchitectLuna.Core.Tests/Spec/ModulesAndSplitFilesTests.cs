using ArchitectLuna.Core.Editing;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Validation;
using ArchitectLuna.Core.Yaml;
using Xunit;

namespace ArchitectLuna.Core.Tests.Spec;

/// <summary>Plan 012: modules, multi-file specs and split model storage.</summary>
public sealed class ModulesAndSplitFilesTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "al-008-" + Guid.NewGuid().ToString("N"));

    public ModulesAndSplitFilesTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string Write(string relative, string content)
    {
        var path = Path.Combine(_dir, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void Include_ReadsOneFeaturePerFile_FromFoldersAndFiles_InOrder()
    {
        var root = Write("solution.yaml", """
            solution: Shop
            include:
              - modules
              - extra.yaml
            features:
              - name: Health
            """);
        Write("modules/catalog/products.yaml", "module: Catalog\nname: Products\nentities:\n  - name: Product\n    fields: [Name: string]\n");
        Write("modules/billing/invoices.yml", "module: Billing\nname: Invoices\nentities:\n  - name: Invoice\n    fields: [Total: decimal]\n");
        Write("modules/README.md", "not yaml, ignored");
        Write("extra.yaml", "name: Reports\nqueries:\n  - name: Sales\n");

        var result = SpecLoader.LoadFile(root, SpecTestData.Vocabulary);

        Assert.True(result.Success, string.Join("\n", result.Errors));
        Assert.Equal(
            new[] { "-/Health", "Billing/Invoices", "Catalog/Products", "-/Reports" },
            result.Spec!.Features.Select(f => $"{f.Module ?? "-"}/{f.Name}"));
    }

    [Fact]
    public void Include_ErrorsNameTheIncludedFile()
    {
        var root = Write("solution.yaml", "solution: Shop\ninclude: [modules, missing]\n");
        Write("modules/bad.yaml", "module: 9Bad\nname: Things\ncolour: red\n");

        var result = SpecLoader.LoadFile(root, SpecTestData.Vocabulary);

        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.StartsWith("modules/bad.yaml (line 3): unknown key 'colour'", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => e.Contains("modules/bad.yaml.module", StringComparison.Ordinal) && e.Contains("'9Bad'", StringComparison.Ordinal));
        Assert.Contains(result.Errors, e => e.Contains("'missing' is neither a file nor a folder", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("../outside.yaml")]
    [InlineData("modules/../../outside.yaml")]
    [InlineData("..")]
    public void Include_OutsideTheSpecsFolder_IsRefused(string entry)
    {
        Write("outside.yaml", "name: Secret\n");
        var root = Write("spec/solution.yaml", $"solution: Shop\ninclude: [{entry}]\n");

        var error = Assert.Single(SpecLoader.LoadFile(root, SpecTestData.Vocabulary).Diagnostics);

        Assert.Equal(SpecErrorCodes.InvalidInclude, error.Code);
        Assert.Contains("outside the spec's folder", error.Message);
    }

    [Fact]
    public void UnquotedRuleWithAComma_IsAnErrorNotABrokenValidator()
    {
        var result = SpecLoader.Load("solution: Shop\nfeatures:\n  - name: A\n    entities:\n      - name: B\n        fields:\n          - name: N\n            type: int\n            rules: [InclusiveBetween(5, 240)]\n", SpecTestData.Vocabulary);

        Assert.Contains(result.Errors, e => e.Contains("unbalanced parentheses", StringComparison.Ordinal));
        Assert.True(SpecLoader.Load("solution: Shop\nfeatures:\n  - name: A\n    entities:\n      - name: B\n        fields:\n          - name: N\n            type: int\n            rules: [\"InclusiveBetween(5, 240)\"]\n", SpecTestData.Vocabulary).Success);
    }

    [Theory]
    [InlineData("[NotEmpty]", "NotEmpty()")]
    [InlineData("NotEmpty", "NotEmpty()")]
    [InlineData("[NotEmpty, EmailAddress]", "NotEmpty(),EmailAddress()")]
    [InlineData("[NotEmpty(), \"MaximumLength(20)\"]", "NotEmpty(),MaximumLength(20)")]
    public void RuleWithoutArguments_GetsItsBrackets(string rules, string expected)
    {
        var result = SpecLoader.Load($"solution: Shop\nfeatures:\n  - name: A\n    entities:\n      - name: B\n        fields:\n          - {{ name: N, type: string, rules: {rules} }}\n    commands:\n      - {{ name: C, fields: [{{ name: Why, type: string, rules: {rules} }}] }}\n", SpecTestData.Vocabulary);

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(expected.Split(','), result.Spec!.Features[0].Entities[0].Fields[0].Rules);
        Assert.Equal(expected.Split(','), result.Spec.Features[0].Commands[0].Fields[0].Rules);
    }

    [Theory]
    [InlineData("[GreaterThan]", "'GreaterThan' needs its arguments in brackets, like 'GreaterThan(0)'.", "GreaterThan(0)")]
    [InlineData("[InclusiveBetween]", "'InclusiveBetween' needs its arguments in brackets, like 'InclusiveBetween(1, 10)'.", "InclusiveBetween(1, 10)")]
    [InlineData("[Positive]", "'Positive' isn't a rule call: each rule ends in brackets, like 'NotEmpty()' or 'GreaterThan(0)'.", null)]
    [InlineData("[NotEmpty().WithMessage]", "'NotEmpty().WithMessage' isn't a rule call: each rule ends in brackets, like 'NotEmpty()' or 'GreaterThan(0)'.", null)]
    public void RuleThatNeedsBrackets_IsAnErrorNotABrokenValidator(string rules, string message, string? suggestion)
    {
        var result = SpecLoader.Load($"solution: Shop\nfeatures:\n  - name: A\n    entities:\n      - name: B\n        fields:\n          - {{ name: N, type: int, rules: {rules} }}\n", SpecTestData.Vocabulary);

        var error = Assert.Single(result.Diagnostics);
        Assert.Equal((SpecErrorCodes.InvalidValue, message, suggestion, 7), (error.Code, error.Message, error.Suggestion, error.Line));
        Assert.EndsWith(".rules[0]", error.Path);
    }

    [Fact]
    public void Include_FromAString_IsRefused()
    {
        var result = SpecLoader.Load("solution: Shop\ninclude: [modules]\n", SpecTestData.Vocabulary);

        Assert.Contains(result.Errors, e => e.Contains("'include' needs the spec to be loaded from a file", StringComparison.Ordinal));
    }

    [Fact]
    public void Save_SplitsFeaturesIntoFiles_AndLoadPutsThemBack()
    {
        var model = Model();
        ModelEditor.AddFeature(model, "Invoices", "Billing");
        ModelEditor.AddEntity(model, "Invoices", new EntityModel { Name = "Invoice", Fields = new() { new FieldModel { Name = "Total", Type = "decimal" } } });
        ModelEditor.AddFeature(model, "Health");
        var path = Path.Combine(_dir, "model.yaml");

        ModelSerializer.Save(path, model);

        Assert.DoesNotContain("Invoice", File.ReadAllText(path));
        Assert.True(File.Exists(Path.Combine(_dir, "features", "Billing", "Invoices.yaml")));
        Assert.True(File.Exists(Path.Combine(_dir, "features", "Health.yaml")));

        var loaded = ModelSerializer.Load(path);
        Assert.Equal(new[] { "Billing/Invoices", "-/Health" }, loaded.Features.Select(f => $"{f.Module ?? "-"}/{f.Name}"));
        Assert.Equal(5, loaded.Features[0].Commands.Count + loaded.Features[0].Queries.Count);
    }

    [Fact]
    public void Save_RemovesFilesOfFeaturesThatAreGone()
    {
        var model = Model();
        ModelEditor.AddFeature(model, "Invoices", "Billing");
        var path = Path.Combine(_dir, "model.yaml");
        ModelSerializer.Save(path, model);

        model.Features.Clear();
        ModelSerializer.Save(path, model);

        Assert.False(Directory.Exists(Path.Combine(_dir, "features", "Billing")));
        Assert.Empty(ModelSerializer.Load(path).Features);
    }

    [Fact]
    public void Load_StillReadsALegacySingleFileModel()
    {
        var legacy = Model();
        ModelEditor.AddFeature(legacy, "Invoices");
        var path = Path.Combine(_dir, "model.yaml");
        File.WriteAllText(path, ModelSerializer.Serialize(legacy));

        Assert.Equal("Invoices", Assert.Single(ModelSerializer.Load(path).Features).Name);
    }

    [Fact]
    public void ModuleFeatures_RouteUnderTheModule_AndGroupControllersByRoute()
    {
        var model = Model();
        ModelEditor.AddFeature(model, "Invoices", "Billing");
        ModelEditor.AddEntity(model, "Invoices", new EntityModel { Name = "Invoice" });
        ModelEditor.AddEntity(model, "Invoices", new EntityModel { Name = "LineItem" });
        ModelEditor.AddCommand(model, "Invoices", "VoidInvoice", CommandKind.Update, new List<FieldModel>(), null);
        var feature = model.Features[0];

        Assert.Equal("/api/billing/invoices", RouteInference.CommandRoute(feature, feature.Commands.First(c => c.Name == "CreateInvoice")));
        Assert.Equal("/api/billing/invoices/line-items/{id}", RouteInference.CommandRoute(feature, feature.Commands.First(c => c.Name == "UpdateLineItem")));
        Assert.Equal("/api/billing/invoices/{id}/void-invoice", RouteInference.CommandRoute(feature, feature.Commands.First(c => c.Name == "VoidInvoice")));

        Assert.Equal("InvoicesController", RouteInference.ControllerName(feature, "Invoice"));
        Assert.Equal("LineItemsController", RouteInference.ControllerName(feature, "LineItem"));
        Assert.Equal("InvoicesController", RouteInference.ControllerName(feature, null));
    }

    [Fact]
    public void Validator_RejectsAnEntityNameUsedInTwoFeatures_AndABadModuleName()
    {
        var model = Model();
        ModelEditor.AddFeature(model, "Invoices", "Billing");
        ModelEditor.AddEntity(model, "Invoices", new EntityModel { Name = "Customer" });
        ModelEditor.AddFeature(model, "Customers", "Crm-Thing");
        ModelEditor.AddEntity(model, "Customers", new EntityModel { Name = "Customer" });

        var errors = ModelValidator.Validate(model).Errors;

        Assert.Contains(errors, e => e.Contains("entity 'Customer' exists in both feature 'Invoices' and feature 'Customers'", StringComparison.Ordinal));
        Assert.Contains(errors, e => e.Contains("module 'Crm-Thing' is not a valid C# name", StringComparison.Ordinal));
    }

    [Fact]
    public void SpecDiff_TreatsAModuleMoveAsRemoveAndAdd()
    {
        var before = Model();
        ModelEditor.AddFeature(before, "Invoices", "Billing");
        var after = Model();
        ModelEditor.AddFeature(after, "Invoices", "Finance");

        var diff = SpecDiff.Compare(before, after);

        Assert.Equal(new[] { "feature Finance/Invoices" }, diff.Added);
        Assert.Equal(new[] { "feature Billing/Invoices" }, diff.Removed);
    }

    private static ArchitectModel Model() => new()
    {
        SolutionName = "Shop",
        Namespace = "Shop",
        Adapter = "mediator",
        Layout = SolutionLayout.CleanArchitecture,
    };
}
