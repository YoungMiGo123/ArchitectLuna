using System.Text.RegularExpressions;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>Plan 015, gap 5: edits outside a protected region are named by plan and copied by apply before they go.</summary>
public sealed class OverwrittenEditsTests : IDisposable
{
    private const string Yaml = """
        solution: Shop
        adapter: mediator
        persistence: in-memory
        architecture: vertical-slice
        features:
          - name: Orders
            entities: [{ name: Order, fields: [Code: string] }]
            commands: [{ name: ShipOrder, kind: update }]
        """;

    private const string Handler = "src/Shop.Api/Features/Orders/ShipOrder/ShipOrderHandler.cs";
    private const string Result = "src/Shop.Api/Features/Orders/ShipOrder/ShipOrderResult.cs";
    private const string Entity = "src/Shop.Api/Persistence/Entities/Order.cs";

    private readonly string _folder = Directory.CreateTempSubdirectory("architect-luna-edits").FullName;

    private string Spec => Path.Combine(_folder, "spec.yaml");

    private string Root => Path.Combine(_folder, "Shop");

    private string ManifestPath => Path.Combine(Root, ".architect", "manifest.json");

    public OverwrittenEditsTests()
    {
        File.WriteAllText(Spec, Yaml);
        Directory.CreateDirectory(Path.Combine(Root, ".architect"));
        ModelSerializer.Save(Path.Combine(Root, ".architect", "model.yaml"), GenerationTestHarness.ModelFrom(Yaml));
        Apply();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Full(string path) => Path.Combine(Root, path.Replace('/', Path.DirectorySeparatorChar));

    private void Edit(string path, Func<string, string> change)
    {
        var before = File.ReadAllText(Full(path));
        var after = change(before);
        Assert.NotEqual(before, after);
        File.WriteAllText(Full(path), after);
    }

    private SpecApplier.ApplyResult Apply(bool allowRemovals = false)
    {
        var result = SpecApplier.Apply(new SpecApplier.Options(Spec, null, allowRemovals, Format: false));
        Assert.True(result.ExitCode == 0, result.Heading + string.Join("\n", result.Errors));
        return result;
    }

    private string[] Planned(bool allowRemovals = false)
    {
        var assessment = SpecApplier.Assess(Spec, null, allowRemovals);
        var json = SpecReports.PlanJson(assessment, SpecPlanner.Files(assessment), SpecPlanner.Endpoints(assessment));
        return json["files"]!["overwrittenEdits"]!.AsArray().Select(p => p!.GetValue<string>()).ToArray();
    }

    [Fact]
    public void EditsOutsideRegions_AreListed_BackedUp_AndReportedOnce()
    {
        Edit(Handler, c => c.Replace("throw new NotImplementedException();", "return Done();"));
        Assert.Empty(Planned()); // inside the region: kept, so nothing is lost

        Edit(Handler, c => c.Replace("public sealed class", "[Obsolete]\npublic sealed class"));
        Edit(Result, c => c.Replace("(Guid Id)", "(Guid Id, string Tracking)"));
        var edited = File.ReadAllText(Full(Result));
        Assert.Equal(new[] { Handler, Result }, Planned());

        var applied = SpecReports.ApplyJson(Apply())["files"]!["overwrittenEdits"]!.AsArray();
        Assert.Equal(new[] { Handler, Result }, applied.Select(f => (string)f!["path"]!));
        Assert.Equal($".architect/overwritten/{Result}", (string)applied[1]!["backup"]!);
        Assert.Equal(edited, File.ReadAllText(Full($".architect/overwritten/{Result}")));
        Assert.DoesNotContain("Tracking", File.ReadAllText(Full(Result)));
        Assert.Contains("return Done();", File.ReadAllText(Full(Handler)));

        Assert.Empty(Planned());
        Assert.Empty(Apply().OverwrittenEdits);
    }

    [Fact]
    public void ALaterBackup_KeepsTheEarlierOne()
    {
        foreach (var name in new[] { "First", "Second" })
        {
            Edit(Result, c => c.Replace("(Guid Id)", $"(Guid Id, string {name})"));
            Apply();
        }

        Assert.Contains("First", File.ReadAllText(Full($".architect/overwritten/{Result}")));
        Assert.Contains("Second", File.ReadAllText(Full($".architect/overwritten/{Result}.2")));
    }

    [Fact]
    public void FormattingIsNotAnEdit_EvenWhenTheSpecChangesToo()
    {
        // What `dotnet format` does: whitespace, sorted usings, unused usings gone.
        foreach (var path in ManifestStore.Load(ManifestPath).GeneratedFiles)
        {
            Edit(path, c =>
            {
                var usings = Regex.Matches(c, @"^using [^(\n]*;\r?\n", RegexOptions.Multiline).Select(m => m.Value).ToList();
                foreach (var line in usings)
                {
                    c = c.Replace(line, string.Empty);
                }

                return string.Concat(usings.Skip(1).Reverse()) + c.Replace("    ", "\t") + "\n\n";
            });
        }

        File.WriteAllText(Spec, Yaml.Replace("[Code: string]", "[Code: string, Total: long]"));
        Assert.Empty(Planned());
    }

    [Fact]
    public void AnAddedUsingIsAnEdit()
    {
        Edit(Result, c => "using System.Text;\n" + c);
        Assert.Equal(new[] { Result }, Planned());
    }

    [Fact]
    public void AnEditTheNewCodeAlreadyHas_IsNotLost()
    {
        Edit(Entity, c => c.Replace("public string Code { get; set; } = string.Empty;", "public string Code { get; set; } = string.Empty;\n\n    public long Total { get; set; }"));
        Assert.Equal(new[] { Entity }, Planned());

        File.WriteAllText(Spec, Yaml.Replace("[Code: string]", "[Code: string, Total: long]"));
        Assert.Empty(Planned());
    }

    [Fact]
    public void AManifestWithoutHashes_RaisesNoAlarm_AndGetsThemOnTheNextApply()
    {
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(ManifestPath))!.AsObject();
        Assert.True(json.Remove("FileHashes"));
        File.WriteAllText(ManifestPath, json.ToJsonString());
        Edit(Result, c => c.Replace("(Guid Id)", "(Guid Id, string Tracking)"));

        Assert.Empty(Planned());
        Assert.Empty(Apply().OverwrittenEdits);
        var manifest = ManifestStore.Load(ManifestPath);
        Assert.Equal(manifest.GeneratedFiles, manifest.FileHashes.Keys);
        Edit(Result, c => c.Replace("(Guid Id)", "(Guid Id, string Tracking)"));
        Assert.Equal(new[] { Result }, Planned());
    }

    [Fact]
    public void AFileOfYoursInTheWay_IsBackedUp()
    {
        const string mine = "src/Shop.Api/Features/Orders/HoldOrder/HoldOrderResult.cs";
        Directory.CreateDirectory(Path.GetDirectoryName(Full(mine))!);
        File.WriteAllText(Full(mine), "public class Mine;");
        File.WriteAllText(Spec, Yaml.Replace("{ name: ShipOrder, kind: update }", "{ name: ShipOrder, kind: update }, { name: HoldOrder, kind: update }"));

        Assert.Equal(new[] { mine }, Planned());
        Assert.Equal(mine, Assert.Single(Apply().OverwrittenEdits).RelativePath);
        Assert.Equal("public class Mine;", File.ReadAllText(Full($".architect/overwritten/{mine}")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AValidatorWhoseLastRuleWent_IsDeleted_UnlessItHoldsHandWrittenCode(bool edited)
    {
        const string validator = "src/Shop.Api/Features/Orders/LateOrders/LateOrdersValidator.cs";
        string WithQuery(string rules) => Yaml + $"\n    queries: [{{ name: LateOrders, params: [{{ name: Days, type: int{rules} }}] }}]";
        File.WriteAllText(Spec, WithQuery(", rules: [GreaterThan(0)]"));
        Apply();
        Assert.Contains("GreaterThan(0)", File.ReadAllText(Full(validator)));
        if (edited)
        {
            Edit(validator, c => c + "\n// mine\npublic sealed class Mine;");
        }

        File.WriteAllText(Spec, WithQuery(string.Empty));
        var plan = SpecPlanner.Files(SpecApplier.Assess(Spec, null, allowRemovals: false))!;
        var result = Apply();

        Assert.Equal(edited ? [validator] : [], plan.Leftovers);
        Assert.Equal(edited ? [] : [validator], plan.Delete.Select(d => d.Path));
        Assert.Equal(plan.Leftovers, result.Leftovers);
        Assert.Equal(edited, File.Exists(Full(validator)));
    }

    [Fact]
    public void ARemovedFileEditedOutsideItsRegions_IsBackedUpToo()
    {
        Edit(Result, c => c.Replace("(Guid Id)", "(Guid Id, string Tracking)"));
        File.WriteAllText(Spec, Yaml.Replace("    commands: [{ name: ShipOrder, kind: update }]", string.Empty));

        var assessment = SpecApplier.Assess(Spec, null, allowRemovals: true);
        Assert.True(SpecPlanner.Files(assessment)!.Delete.Single(d => d.Path == Result).HandEdited);
        Assert.Equal($".architect/removed/{Result}", Apply(allowRemovals: true).Pruned.Single(p => p.RelativePath == Result).BackupPath);
        Assert.False(ManifestStore.Load(ManifestPath).FileHashes.ContainsKey(Result));
    }
}
