using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using Xunit;
using static ArchitectLuna.Mcp.Tests.McpTestSupport;

namespace ArchitectLuna.Mcp.Tests;

/// <summary>The tools' logic in-process: results, error shapes and the workspace guard. Nothing here runs dotnet.</summary>
public sealed class ServiceTests
{
    private static ArchitectLunaService ServiceFor(TempFolder temp) => new(new WorkspaceRoots([temp.Path]));

    [Fact]
    public async Task InitSpec_WritesAStarterAndTheSchema_AndRefusesToOverwrite()
    {
        using var temp = new TempFolder();
        var service = ServiceFor(temp);

        var json = await service.InitSpecAsync("shop.yaml", "ShopService", null, "efcore-postgres", null, null, overwrite: false, writeSchema: true, default);

        AssertOk(json);
        Assert.Equal(temp.Combine("shop.yaml"), json["spec"]!.GetValue<string>());
        Assert.Contains("solution: ShopService", File.ReadAllText(temp.Combine("shop.yaml")));
        Assert.Contains("persistence: efcore-postgres", json["text"]!.GetValue<string>());
        Assert.True(File.Exists(temp.Combine("architect-luna.spec.schema.json")));
        Assert.Contains("- features", json["text"]!.GetValue<string>());
        // Returned, not saved: a leftover example would become part of the solution.
        Assert.False(File.Exists(temp.Combine("features", "orders.yaml")));
        AssertOk(await service.ValidateSpecAsync("shop.yaml", null, default));

        // The documented next step: one file per feature, each checked on its own, then together.
        var feature = await service.WriteSpecAsync(json["exampleFeature"]!["path"]!.GetValue<string>(), json["exampleFeature"]!["text"]!.GetValue<string>(), default);
        AssertOk(feature);
        Assert.True(feature["featureFile"]!.GetValue<bool>());
        Assert.Null(feature["solution"]);
        var whole = await service.ValidateSpecAsync("shop.yaml", null, default);
        AssertOk(whole);
        Assert.Contains(whole["endpoints"]!.AsArray(), e => e!["route"]!.GetValue<string>() == "/api/v1/orders");

        var again = await service.InitSpecAsync("shop.yaml", null, null, null, null, null, overwrite: false, writeSchema: true, default);
        Assert.Equal(2, again["exitCode"]!.GetValue<int>());
        Assert.Equal("file-exists", FirstErrorCode(again));
    }

    [Fact]
    public async Task InitSpec_WithABadOption_ReturnsTheLoadersErrorAndWritesNothing()
    {
        using var temp = new TempFolder();

        var json = await ServiceFor(temp).InitSpecAsync("x.yaml", "X", "masstransit", null, null, null, false, true, default);

        Assert.False(json["ok"]!.GetValue<bool>());
        Assert.Equal(64, json["exitCode"]!.GetValue<int>());
        Assert.False(File.Exists(temp.Combine("x.yaml")));
    }

    [Fact]
    public async Task ValidateSpecText_ReportsLineColumnAndSuggestion()
    {
        using var temp = new TempFolder();

        var json = await ServiceFor(temp).ValidateSpecAsync(null, "solution: Foo\nadaptr: mediator\n", default);

        Assert.Equal(1, json["exitCode"]!.GetValue<int>());
        var error = json["errors"]![0]!;
        Assert.Equal("unknown-key", error["code"]!.GetValue<string>());
        Assert.Equal(2, error["line"]!.GetValue<int>());
        Assert.Equal("adapter", error["suggestion"]!.GetValue<string>());
        Assert.Equal("(specText)", json["spec"]!.GetValue<string>());
    }

    [Fact]
    public async Task ValidateSpec_EverySample_IsValid()
    {
        using var temp = new TempFolder();
        var service = ServiceFor(temp);
        Assert.NotEmpty(ArchitectLunaService.SampleNames());

        foreach (var name in ArchitectLunaService.SampleNames())
        {
            var json = await service.ValidateSpecAsync(null, ArchitectLunaService.Sample(name), default);
            AssertOk(json);
            Assert.NotEmpty(json["endpoints"]!.AsArray());
        }
    }

    [Fact]
    public async Task ValidateSpec_WithNeitherPathNorText_IsABadRequest()
    {
        using var temp = new TempFolder();

        var json = await ServiceFor(temp).ValidateSpecAsync(null, null, default);

        Assert.Equal(64, json["exitCode"]!.GetValue<int>());
    }

    [Fact]
    public async Task WriteSpec_SavesAndValidates()
    {
        using var temp = new TempFolder();

        var json = await ServiceFor(temp).WriteSpecAsync("specs/billing.yaml", ArchitectLunaService.Sample("billing")!, default);

        AssertOk(json);
        Assert.Equal("write_spec", json["command"]!.GetValue<string>());
        Assert.Equal("BillingService", json["solution"]!.GetValue<string>());
        Assert.True(File.Exists(temp.Combine("specs", "billing.yaml")));
        Assert.Contains("one file per feature", json["next"]![0]!.GetValue<string>());
    }

    [Fact]
    public async Task WriteSpec_FeatureFileWithATypo_ReportsTheTypoNotAMissingSolution()
    {
        using var temp = new TempFolder();

        var json = await ServiceFor(temp).WriteSpecAsync("features/invoices.yaml", "name: Invoices\nentitys: []\n", default);

        Assert.Equal(1, json["exitCode"]!.GetValue<int>());
        var error = Assert.Single(json["errors"]!.AsArray())!;
        Assert.Equal("unknown-key", error["code"]!.GetValue<string>());
        Assert.Equal("entities", error["suggestion"]!.GetValue<string>());
        Assert.Equal(2, error["line"]!.GetValue<int>());
    }

    [Fact]
    public async Task EverySample_SavedFileByFileAsReturned_IsValid()
    {
        foreach (var name in ArchitectLunaService.SampleNames())
        {
            using var temp = new TempFolder();
            var service = ServiceFor(temp);
            var files = service.GetSample(name)["files"]!.AsArray();
            Assert.Equal("solution.yaml", files[0]!["path"]!.GetValue<string>());

            // Features first, solution.yaml last, as get_sample says.
            foreach (var file in files.Reverse())
            {
                AssertOk(await service.WriteSpecAsync(file!["path"]!.GetValue<string>(), file["text"]!.GetValue<string>(), default));
            }
        }
    }

    [Fact]
    public async Task WriteSpec_OutsideTheWorkspace_IsRefusedAndWritesNothing()
    {
        using var temp = new TempFolder();
        var service = new ArchitectLunaService(new WorkspaceRoots([temp.Combine("inner")]));

        var json = await service.WriteSpecAsync("../evil.yaml", "solution: Evil\n", default);

        Assert.Equal(2, json["exitCode"]!.GetValue<int>());
        Assert.Equal(ArchitectLunaService.OutsideWorkspaceCode, FirstErrorCode(json));
        Assert.False(File.Exists(temp.Combine("evil.yaml")));
    }

    [Fact]
    public async Task Plan_ForANewSolution_ListsEveryFileAndWritesNothing()
    {
        using var temp = new TempFolder();
        var service = ServiceFor(temp);
        await service.WriteSpecAsync("billing.yaml", ArchitectLunaService.Sample("billing")!, default);

        var json = await service.PlanAsync("billing.yaml", "out", allowRemovals: false, default);

        AssertOk(json);
        Assert.Equal("create", json["action"]!.GetValue<string>());
        Assert.Equal(temp.Combine("out", "BillingService"), json["root"]!.GetValue<string>());
        Assert.True(json["files"]!["scaffold"]!.GetValue<bool>());
        Assert.Contains(json["files"]!["create"]!.AsArray(), f => f!.GetValue<string>().EndsWith("CreateInvoiceHandler.cs", StringComparison.Ordinal));
        Assert.False(Directory.Exists(temp.Combine("out")));
    }

    [Fact]
    public async Task UnknownTypeInAnIncludedFile_IsAWarningEverywhere_AndStopsNothing()
    {
        using var temp = new TempFolder();
        var service = ServiceFor(temp);
        await service.WriteSpecAsync("features/orders.yaml", "name: Orders\nentities:\n  - name: Order\n    fields: [Total: decimel]\n", default);
        await service.WriteSpecAsync("shop.yaml", "solution: Shop\ninclude: [features]\n", default);

        var assessment = SpecApplier.Assess(temp.Combine("shop.yaml"), null, allowRemovals: false);
        foreach (var json in new[]
        {
            await service.ValidateSpecAsync("shop.yaml", null, default),
            await service.PlanAsync("shop.yaml", null, false, default),
            SpecReports.ApplyJson(new SpecApplier.ApplyResult(assessment, 0, assessment.Errors, null)),
        })
        {
            AssertOk(json);
            var warning = Assert.Single(json["warnings"]!.AsArray())!;
            Assert.Equal("unknown-type", warning["code"]!.GetValue<string>());
            Assert.Equal("features/orders.yaml.entities[0].fields[0]", warning["path"]!.GetValue<string>());
            Assert.Equal((4, 21), (warning["line"]!.GetValue<int>(), warning["column"]!.GetValue<int>()));
            Assert.Equal("decimal", warning["suggestion"]!.GetValue<string>());
        }
    }

    [Fact]
    public async Task PlanAndApply_WithAnOutputFolderOutsideTheWorkspace_AreRefused()
    {
        using var temp = new TempFolder();
        var service = new ArchitectLunaService(new WorkspaceRoots([temp.Combine("work")]));
        await service.WriteSpecAsync("billing.yaml", ArchitectLunaService.Sample("billing")!, default);

        var plan = await service.PlanAsync("billing.yaml", temp.Combine("elsewhere"), false, default);
        var apply = await service.ApplyAsync("billing.yaml", "../elsewhere", false, false, default);

        Assert.Equal(ArchitectLunaService.OutsideWorkspaceCode, FirstErrorCode(plan));
        Assert.Equal(ArchitectLunaService.OutsideWorkspaceCode, FirstErrorCode(apply));
        Assert.False(Directory.Exists(temp.Combine("elsewhere")));
    }

    [Fact]
    public async Task Apply_WithAnInvalidSpec_StopsWithExitCode1()
    {
        using var temp = new TempFolder();
        var service = ServiceFor(temp);
        await service.WriteSpecAsync("bad.yaml", "solution: Bad\npersistence: mongo\n", default);

        var json = await service.ApplyAsync("bad.yaml", null, false, false, default);

        Assert.Equal(1, json["exitCode"]!.GetValue<int>());
        Assert.Single(Directory.GetFileSystemEntries(temp.Path)); // only bad.yaml
    }

    [Fact]
    public async Task ExportSpec_OnAFolderThatIsNoSolution_SaysSo()
    {
        using var temp = new TempFolder();

        var json = await ServiceFor(temp).ExportSpecAsync(".", null, false, default);

        Assert.Equal(ArchitectLunaService.NotASolutionCode, FirstErrorCode(json));
    }

    [Fact]
    public void Samples_ListAndRead()
    {
        using var temp = new TempFolder();
        var service = ServiceFor(temp);

        var list = service.ListSamples();
        AssertOk(list);
        Assert.Contains(list["samples"]!.AsArray(), s => s!["name"]!.GetValue<string>() == "billing.yaml");

        AssertOk(service.GetSample("billing"));
        // The resource form of a sample is a single text; it must work as one saved file.
        foreach (var name in ArchitectLunaService.SampleNames())
        {
            var loaded = ArchitectLuna.Core.Spec.SpecLoader.Load(ArchitectLunaService.Sample(name)!, ArchitectLuna.Cli.Scaffolding.SpecApplier.Vocabulary);
            Assert.True(loaded.Success, $"{name}: {string.Join("\n", loaded.Errors)}");
            Assert.NotEmpty(loaded.Spec!.Features);
        }

        Assert.Equal(ArchitectLunaService.SampleNotFoundCode, FirstErrorCode(service.GetSample("nope")));
    }

    [Fact]
    public void ToResult_MarksNonZeroExitCodesAsErrors()
    {
        var ok = ArchitectLunaTools.ToResult(new System.Text.Json.Nodes.JsonObject { ["ok"] = true, ["exitCode"] = 0 });
        var refused = ArchitectLunaTools.ToResult(new System.Text.Json.Nodes.JsonObject { ["ok"] = false, ["exitCode"] = 2 });

        Assert.False(ok.IsError);
        Assert.True(refused.IsError);
        Assert.NotNull(refused.StructuredContent);
    }
}
