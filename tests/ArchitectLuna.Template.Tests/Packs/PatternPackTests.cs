using ArchitectLuna.Cli.Packs;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Template.Tests.Packs;

/// <summary>
/// Story 14.10 and plan 024: pack keys in the spec, checked against the pack's schema, templates per
/// use of a key, handler services, the packs' registrations and packages, and the example packs in
/// packs/ against their sample specs (rendered in memory; their prove.sh scripts build and run them).
/// </summary>
public sealed class PatternPackTests
{
    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ArchitectLuna.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("ArchitectLuna.slnx not found above the test folder.");
    }

    private const string ChainPack = """
        id: acme-chain
        version: 1.0.0
        elements:
          schema: schema.json
          keys:
            chain: { on: [command, query], schema: "#/$defs/chain" }
            retries: { on: feature, schema: "#/$defs/retries" }
        templates:
          - id: acme-chain/link
            path: link.sbn
            for: acme-chain/chain
            output: "{{ feature.path }}/{{ operation.name }}/Links/{{ element }}.cs"
          - fill: handler.services
            path: services.sbn
          - fill: handler.before-body
            path: before.sbn
          - fill: registrations.services
            path: registrations.sbn
        packages:
          - { id: Polly.Core, version: 8.5.2, project: infrastructure }
          - { id: Never.Used, version: 1.0.0, project: api, when: "false" }
        """;

    private const string Schema = """
        { "$defs": {
            "chain": { "type": "array", "minItems": 1, "uniqueItems": true, "items": { "type": "string", "pattern": "^[A-Z][A-Za-z0-9]*$", "x-pattern-hint": "be a C# class name" } },
            "retries": { "type": "object", "additionalProperties": false, "required": ["count"],
                         "properties": { "count": { "type": "integer", "minimum": 0, "maximum": 10 }, "mode": { "enum": ["linear", "exponential"] } } } } }
        """;

    private static string ChainPackFolder(PackWorkspace workspace) => workspace.Pack("acme-chain", ChainPack,
        ("schema.json", Schema),
        ("link.sbn", "// link {{ element }} ({{ element_index }}) of {{ operation.name }}\n"),
        ("services.sbn", "{{~ if operation && (ext operation \"acme-chain/chain\") ~}}\n{{ operation.name }}Chain {{ camel operation.name }}Chain\n{{~ end ~}}\n"),
        ("before.sbn", "{{~ if operation && (ext operation \"acme-chain/chain\") ~}}\n        await {{ handler_service (camel operation.name + \"Chain\") }}.RunAsync(message, cancellationToken);\n{{~ end ~}}\n"),
        ("registrations.sbn", "            // {{ features.size }} feature(s), first: {{ features[0].name }}\n"));

    private static string Spec(string adapter, string chain = "[CheckStock, ReserveCredit]", string retries = "{ count: 3 }") => $"""
        solution: Shop
        adapter: {adapter}
        persistence: in-memory
        packs:
          - source: ./acme-chain
        features:
          - name: Orders
            acme-chain/retries: {retries}
            entities:
              - name: Order
                fields:
                  - Number: string
            commands:
              - name: PlaceOrder
                kind: action
                fields: [Number: string]
                returns: [Accepted: bool]
                acme-chain/chain: {chain}
        """;

    private static SpecApplier.Assessment Assess(PackWorkspace workspace, string spec)
    {
        var path = Path.Combine(workspace.Root, "shop.yaml");
        File.WriteAllText(path, spec);
        return SpecApplier.Assess(path, Path.Combine(workspace.Root, "out"), allowRemovals: true);
    }

    [Theory]
    [InlineData("mediator", "_placeOrderChain.RunAsync", "PlaceOrderChain placeOrderChain)")]
    [InlineData("wolverine", "await placeOrderChain.RunAsync", ", PlaceOrderChain placeOrderChain,")]
    public void PackKey_AddsFilesPerItem_ServicesToTheHandler_Registrations_AndPackages(string adapter, string call, string injected)
    {
        using var workspace = new PackWorkspace();
        ChainPackFolder(workspace);
        var assessment = Assess(workspace, Spec(adapter));
        Assert.True(assessment.CanProceed, string.Join("\n", assessment.Errors));

        var files = GenerationRunner.Produce(assessment.Desired!, assessment.Packs);
        var links = files.Where(f => f.RelativePath.Contains("/PlaceOrder/Links/", StringComparison.Ordinal)).ToList();
        Assert.Equal(new[] { "CheckStock.cs", "ReserveCredit.cs" }, links.Select(f => Path.GetFileName(f.RelativePath)));
        Assert.Contains("// link ReserveCredit (1) of PlaceOrder", links[1].Content, StringComparison.Ordinal);

        var handler = files.Single(f => f.RelativePath.EndsWith("/PlaceOrderHandler.cs", StringComparison.Ordinal)).Content;
        Assert.Contains(call, handler, StringComparison.Ordinal);
        Assert.Contains(injected.Replace(", PlaceOrderChain placeOrderChain,", "PlaceOrderChain placeOrderChain,"), handler, StringComparison.Ordinal);

        // A handler without the key gets nothing, and isn't counted as shaped by the pack.
        var create = files.Single(f => f.RelativePath.EndsWith("/CreateOrderHandler.cs", StringComparison.Ordinal));
        Assert.DoesNotContain("Chain", create.Content, StringComparison.Ordinal);
        Assert.Empty(create.Packs);

        var registrations = files.Single(f => f.RelativePath == "src/Shop.Api/PackRegistrations.cs");
        Assert.Contains("[assembly: HostingStartup(typeof(Shop.Api.PackRegistrations))]", registrations.Content, StringComparison.Ordinal);
        Assert.Contains("// 1 feature(s), first: Orders", registrations.Content, StringComparison.Ordinal);

        var packages = assessment.Packs!.Catalog.Packages(GenerationRunner.ContextFor(assessment.Desired!));
        Assert.Equal(new[] { ("src/Shop.Infrastructure", "Polly.Core", "8.5.2") }, packages.Select(p => (p.ProjectRoot, p.Id, p.Version)));
    }

    [Fact]
    public void RemovingTheKey_RemovesItsFiles_AndThePlanSaysTheKeyChanged()
    {
        using var workspace = new PackWorkspace();
        ChainPackFolder(workspace);
        var with = Assess(workspace, Spec("mediator"));
        var without = Assess(workspace, Spec("mediator").Replace("        acme-chain/chain: [CheckStock, ReserveCredit]", string.Empty));
        Assert.True(without.CanProceed, string.Join("\n", without.Errors));
        Assert.DoesNotContain(GenerationRunner.Produce(without.Desired!, without.Packs), f => f.RelativePath.Contains("/Links/", StringComparison.Ordinal));

        var diff = SpecDiff.Compare(with.Desired!, without.Desired!);
        Assert.Contains("acme-chain/chain on command Orders.PlaceOrder removed", diff.Changed);
    }

    [Theory]
    [InlineData("acme-chain/chian: [A]", "has no key 'acme-chain/chian'", "acme-chain/chain")]
    [InlineData("other-pack/chain: [A]", "is a key of pack 'other-pack', which isn't in packs:", null)]
    public void UnknownPackKey_IsAnError_WithTheLine_AndASuggestion(string line, string message, string? suggestion)
    {
        using var workspace = new PackWorkspace();
        ChainPackFolder(workspace);
        var assessment = Assess(workspace, Spec("mediator").Replace("acme-chain/chain: [CheckStock, ReserveCredit]", line));
        var error = Assert.Single(assessment.Errors);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
        Assert.Equal(suggestion, error.Suggestion);
        Assert.Equal(18, error.Line);
    }

    [Theory]
    [InlineData("[checkStock]", "[0]", "should be a C# class name")]
    [InlineData("[A, A]", "[1]", "is listed more than once")]
    [InlineData("[]", "", "needs at least 1 item")]
    [InlineData("CheckStock", "", "should be a list, not text")]
    public void BadValue_IsAnError_AtTheItem(string chain, string pathEnd, string message)
    {
        using var workspace = new PackWorkspace();
        ChainPackFolder(workspace);
        var error = Assert.Single(Assess(workspace, Spec("mediator", chain)).Errors);
        Assert.Equal("features[0].commands[0].acme-chain/chain" + pathEnd, error.Path);
        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ count: 3, mode: exponential }", null)]
    [InlineData("{ count: 11 }", "the most it can be is 10")]
    [InlineData("{ count: 2.5 }", "should be a whole number")]
    [InlineData("{ count: '3' }", "should be a whole number, not text")]
    [InlineData("{ count: 3, mdoe: linear }", "unknown key 'mdoe'")]
    [InlineData("{ mode: linear }", "'count' is required")]
    [InlineData("{ count: 1, mode: linaer }", "allowed: linear, exponential")]
    public void Numbers_Enums_AndKeys_AreCheckedAgainstTheSchema(string retries, string? message)
    {
        using var workspace = new PackWorkspace();
        ChainPackFolder(workspace);
        var errors = Assess(workspace, Spec("mediator", retries: retries)).Errors;
        if (message is null)
        {
            Assert.Empty(errors);
        }
        else
        {
            Assert.Contains(errors, e => e.Message.Contains(message, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void KeyOnTheWrongElement_IsAnError()
    {
        using var workspace = new PackWorkspace();
        ChainPackFolder(workspace);
        var spec = Spec("mediator").Replace("    acme-chain/retries: { count: 3 }\n", "    acme-chain/chain: [A]\n");
        var error = Assert.Single(Assess(workspace, spec).Errors);
        Assert.Contains("goes on a command or query, not on a feature", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PackKeyOnAField_IsAnUnknownKey()
    {
        var loaded = SpecLoader.Load("solution: Shop\nfeatures:\n  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - { name: Number, type: string, acme-chain/x: 1 }\n", SpecApplier.Vocabulary);
        Assert.Contains(loaded.Diagnostics, d => d.Code == SpecErrorCodes.UnknownKey && d.Message.Contains("Pack keys (like this one) go on", StringComparison.Ordinal));
    }

    [Fact]
    public void SpecExport_WritesPackKeysBack_AndTheyLoadTheSame()
    {
        using var workspace = new PackWorkspace();
        ChainPackFolder(workspace);
        var assessment = Assess(workspace, Spec("mediator"));
        var exported = SpecWriter.Write(SpecExporter.Export(assessment.Desired!, "in-memory", "net10.0", "slnx") with { Packs = assessment.Spec!.Packs });
        var reloaded = SpecLoader.Load(exported, SpecApplier.Vocabulary);
        Assert.True(reloaded.Success, string.Join("\n", reloaded.Diagnostics));
        Assert.Equal("[\"CheckStock\",\"ReserveCredit\"]", SpecExtensions.ToText(reloaded.Spec!.Features[0].Commands[0].Extensions!["acme-chain/chain"]));
        Assert.Equal("{\"count\":3}", SpecExtensions.ToText(reloaded.Spec.Features[0].Extensions!["acme-chain/retries"]));
    }

    [Fact]
    public void PackPackages_AreOneLabelledGroup_RewrittenAndRemoved()
    {
        const string project = "<Project Sdk=\"Microsoft.NET.Sdk\">\n\n  <ItemGroup>\n    <PackageReference Include=\"Mapster\" Version=\"7.4.0\" />\n  </ItemGroup>\n\n</Project>";
        var with = PackPackages.WithPackGroup(project, new[] { ("Polly.Core", "8.5.2"), ("Mapster", "10.0.0") });
        Assert.Contains("<ItemGroup Label=\"architect-luna packs\">\n    <PackageReference Include=\"Polly.Core\" Version=\"8.5.2\" />\n  </ItemGroup>\n\n</Project>", with, StringComparison.Ordinal);
        Assert.DoesNotContain("Version=\"10.0.0\"", with, StringComparison.Ordinal); // already referenced by the team: left alone
        Assert.Equal(with, PackPackages.WithPackGroup(with, new[] { ("Polly.Core", "8.5.2") }));
        Assert.Equal(project, PackPackages.WithPackGroup(with, Array.Empty<(string, string)>()));
    }

    public static TheoryData<string> SampleSpecs()
    {
        var data = new TheoryData<string>();
        foreach (var spec in Directory.GetFiles(Path.Combine(RepoRoot(), "packs", "samples"), "*.yaml", SearchOption.AllDirectories)
                     .Where(f => !Path.GetFileName(f).StartsWith("bad", StringComparison.Ordinal))
                     .Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetRelativePath(RepoRoot(), spec).Replace('\\', '/'));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(SampleSpecs))]
    public void ExamplePack_SampleSpec_IsValid_AndRenders(string spec)
    {
        var path = Path.Combine(RepoRoot(), spec);
        var output = Directory.CreateTempSubdirectory("luna-sample-").FullName;
        try
        {
            var assessment = SpecApplier.Assess(path, Path.Combine(output, "out"), allowRemovals: false);
            Assert.True(assessment.CanProceed, string.Join("\n", assessment.Errors));
            var files = GenerationRunner.Produce(assessment.Desired!, assessment.Packs);
            Assert.Contains(files, f => f.Packs.Count > 0);
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }

    [Fact]
    public void ExamplePack_BadSpecs_AreRefusedByValidate()
    {
        foreach (var spec in Directory.GetFiles(Path.Combine(RepoRoot(), "packs", "samples"), "bad*.yaml", SearchOption.AllDirectories))
        {
            var result = ArchitectLuna.Cli.Commands.ValidateCommand.Validate(spec);
            Assert.True(result.Errors.Count > 0, $"{spec} should not be valid");
        }
    }
}

/// <summary>`packs check` (plan 024, story 14.19): load, layer, render fixtures, and version rules against the published version.</summary>
public sealed class PackCheckTests
{
    private const string V1 = """
        id: acme-rules
        version: 1.0.0
        options:
          strict: { type: boolean, default: true }
        elements:
          schema: schema.json
          keys:
            rule: { on: command, schema: "#/$defs/rule" }
        templates:
          - fill: handler.before-body
            path: before.sbn
        """;

    private static string Pack(PackWorkspace workspace, string name, string yaml, string before = "") =>
        workspace.Pack(name, yaml, ("schema.json", "{ \"$defs\": { \"rule\": { \"type\": \"string\" } } }"), ("before.sbn", before));

    [Theory]
    [InlineData("version: 1.0.1", "", "", "1.0.1", null)]                                       // template text only: a patch
    [InlineData("version: 1.0.1", "rule: { on: command, schema: \"#/$defs/rule\" }", "rule: { on: command, schema: \"#/$defs/rule\" }\n    note: { on: query }", "1.1.0", "a minor change needs 1.1.0")]
    [InlineData("version: 1.1.0", "rule: { on: command, schema: \"#/$defs/rule\" }", "rule: { on: query, schema: \"#/$defs/rule\" }", "2.0.0", "a major change needs 2.0.0")]
    [InlineData("version: 2.0.0", "options:\n  strict: { type: boolean, default: true }\n", "", "2.0.0", null)]   // an option removed: major, and 2.0.0 is enough
    public void VersionRules_RefuseANumberTooLowForTheChange(string version, string from, string to, string needed, string? error)
    {
        using var workspace = new PackWorkspace();
        var previous = Pack(workspace, "v1", V1);
        var nextYaml = V1.Replace("version: 1.0.0", version);
        if (from.Length > 0)
        {
            nextYaml = nextYaml.Replace(from, to);
        }

        var next = Pack(workspace, "next", nextYaml, "        // changed\n");
        var result = PackCheck.Run(next, Array.Empty<string>(), previous);
        Assert.Equal(needed, result.NeededVersion);
        if (error is null)
        {
            Assert.True(result.Errors.Count == 0, string.Join("\n", result.Errors));
        }
        else
        {
            Assert.Contains(result.Errors, e => e.Contains(error, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void AFixtureThatDoesntUseThePack_OrDoesntRender_IsAnError()
    {
        using var workspace = new PackWorkspace();
        var folder = Pack(workspace, "acme-rules", V1, "{{ no_such_variable }}\n");
        var spec = Path.Combine(workspace.Root, "fixture.yaml");
        File.WriteAllText(spec, "solution: Shop\npersistence: in-memory\npacks:\n  - source: ./acme-rules\nfeatures:\n  - name: Orders\n    entities:\n      - name: Order\n        fields: [Number: string]\n");
        var result = PackCheck.Run(folder, new[] { spec }, null);
        Assert.Contains(result.Errors, e => e.Contains("no_such_variable", StringComparison.Ordinal));

        var other = Path.Combine(workspace.Root, "other.yaml");
        File.WriteAllText(other, "solution: Shop\npersistence: in-memory\nfeatures: []\n");
        Assert.Contains(PackCheck.Run(Pack(workspace, "fine", V1), new[] { other }, null).Errors, e => e.Contains("doesn't use acme-rules", StringComparison.Ordinal));
    }
}
