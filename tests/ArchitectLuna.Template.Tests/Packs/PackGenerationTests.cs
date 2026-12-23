using ArchitectLuna.Cli.Packs;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using ArchitectLuna.Templates;
using Xunit;

namespace ArchitectLuna.Template.Tests.Packs;

/// <summary>Pack folders under one temp root, deleted afterwards.</summary>
internal sealed class PackWorkspace : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("luna-packs-").FullName;

    public string Pack(string name, string packYaml, params (string Path, string Text)[] files)
    {
        var folder = Path.Combine(Root, name);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "pack.yaml"), packYaml);
        foreach (var (path, text) in files)
        {
            var full = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, text);
        }

        return folder;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}

/// <summary>
/// Stories 14.3 and 14.4 (plan 020): templates by id over layers, hooks, files a pack adds, strict
/// mode, and the checks that stop a run before anything is written.
/// </summary>
public sealed class PackGenerationTests
{
    private const string Spec = """
        solution: Shop
        adapter: ADAPTER
        persistence: in-memory
        architecture: clean-architecture
        features:
          - name: Products
            entities:
              - name: Product
                fields:
                  - Name: string
                  - name: PriceCents
                    type: long
                    rules: [GreaterThan(0)]
          - name: Orders
            entities:
              - name: Order
                fields:
                  - Number: string
        """;

    private static ArchitectModel Model(string adapter = "mediator") => GenerationTestHarness.ModelFrom(Spec.Replace("ADAPTER", adapter));

    private static PackSet Packs(params (string Folder, IReadOnlyDictionary<string, string>? Options)[] packs)
    {
        var (set, errors) = PackSet.Resolve(packs.Select(p => new PackSpec(p.Folder, null, p.Options)).ToList(), "/", "/", null);
        Assert.True(set is not null, string.Join("\n", errors));
        return set!;
    }

    private static IReadOnlyList<string> Errors(params string[] folders)
    {
        var (set, errors) = PackSet.Resolve(folders.Select(f => new PackSpec(f)).ToList(), "/", "/", null);
        Assert.Null(set);
        return errors;
    }

    private static Dictionary<string, string> ByPath(IEnumerable<GeneratedFile> files) =>
        files.GroupBy(f => f.RelativePath).ToDictionary(g => g.Key, g => g.Last().Content);

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Override_ChangesOnlyTheFilesOfThatTemplate(string adapter)
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("rules", "id: acme/rules\nversion: 1.0.0\ntemplates:\n  - override: shared/validator\n    path: v.sbn",
            ("v.sbn", "// house validator for {{ message_name }}\n"));

        var before = ByPath(GenerationRunner.Produce(Model(adapter)));
        var produced = GenerationRunner.Produce(Model(adapter), Packs((folder, null)));
        var after = ByPath(produced);

        Assert.Equal(before.Keys.Order(), after.Keys.Order());
        var changed = before.Keys.Where(k => before[k] != after[k]).ToList();
        Assert.NotEmpty(changed);
        Assert.All(changed, path => Assert.EndsWith("Validator.cs", path));
        Assert.All(produced.Where(f => changed.Contains(f.RelativePath)), f => Assert.Equal(new[] { "acme/rules" }, f.Packs));
        Assert.All(produced.Where(f => !changed.Contains(f.RelativePath)), f => Assert.Empty(f.Packs));
        Assert.Equal("// house validator for CreateProductCommand\n", after.Single(f => f.Key.EndsWith("CreateProductValidator.cs")).Value);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void Fill_ChangesOnlyThatSpot(string adapter)
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("trace", "id: acme/trace\nversion: 1.0.0\ntemplates:\n  - fill: handler.before-body\n    path: f.sbn",
            ("f.sbn", "        // trace {{ handler_name }}"));

        var before = ByPath(GenerationRunner.Produce(Model(adapter)));
        var after = ByPath(GenerationRunner.Produce(Model(adapter), Packs((folder, null))));
        var path = before.Keys.Single(k => k.EndsWith("/CreateProductHandler.cs"));

        var beforeLines = before[path].Split('\n').ToList();
        var afterLines = after[path].Split('\n').ToList();
        var inserted = afterLines.IndexOf("        // trace CreateProductHandler");
        Assert.True(inserted > 0, after[path]);
        afterLines.RemoveAt(inserted);
        Assert.Equal(beforeLines, afterLines);
        Assert.Equal("        // <architect:region name=\"handler-body\">", afterLines[inserted]);
        Assert.Equal(before.Keys.Where(k => k.EndsWith("Handler.cs")).Order(), before.Keys.Where(k => before[k] != after[k]).Order());
    }

    [Fact]
    public void FillsFromTwoPacks_AreBothInserted_InLayerOrder_AndTheLastOverrideWins()
    {
        using var workspace = new PackWorkspace();
        var first = workspace.Pack("one", "id: acme/one\nversion: 1.0.0\ntemplates:\n  - fill: validator.rules\n    path: f.sbn\n  - override: shared/mappings\n    path: m.sbn",
            ("f.sbn", "        // one"), ("m.sbn", "// one mappings"));
        var second = workspace.Pack("two", "id: acme/two\nversion: 1.0.0\ntemplates:\n  - fill: validator.rules\n    path: f.sbn\n  - override: shared/mappings\n    path: m.sbn",
            ("f.sbn", "        // two"), ("m.sbn", "// two mappings"));

        var files = GenerationRunner.Produce(Model(), Packs((first, null), (second, null)));
        var validator = files.Single(f => f.RelativePath.EndsWith("/CreateProductValidator.cs"));
        Assert.Contains("        // one\n        // two\n    }", validator.Content);
        Assert.Equal(new[] { "acme/one", "acme/two" }, validator.Packs);
        Assert.Equal("// two mappings", files.First(f => f.RelativePath.EndsWith("Mappings.cs")).Content);
    }

    [Fact]
    public void Include_ResolvesThroughTheLayers()
    {
        using var workspace = new PackWorkspace();
        var record = workspace.Pack("record", "id: acme/record\nversion: 1.0.0\ntemplates:\n  - override: shared/record\n    path: r.sbn",
            ("r.sbn", "// record from acme/record"));
        var folder = workspace.Pack("inc", "id: acme/inc\nversion: 1.0.0\ntemplates:\n  - override: shared/validator\n    path: v.sbn",
            ("v.sbn", "// wrapped\n{{ include \"shared/record\" }}"));

        var validator = GenerationRunner.Produce(Model(), Packs((record, null), (folder, null))).Single(f => f.RelativePath.EndsWith("/CreateProductValidator.cs"));
        Assert.Equal("// wrapped\n// record from acme/record", validator.Content);

        // An included template sees the variables of the one including it; strict mode names the included file.
        var alone = Assert.Throws<TemplateRenderException>(() => GenerationRunner.Produce(Model(), Packs((folder, null))));
        Assert.Contains("shared/record", alone.Message);
        Assert.Contains("record_name", alone.Message);
    }

    [Fact]
    public void AddedFiles_RenderOncePerElement_WithOptionsAndWhen()
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("audit", """
            id: acme/audit
            version: 1.0.0
            options:
              enabled: { type: boolean, default: true }
              suffix: { type: string, default: Audit }
            templates:
              - id: acme/audit/entry
                path: entry.sbn
                for: entity
                when: options.enabled && entity.name != "Order"
                output: "{{ layout.domain.path }}/Audit/{{ entity.name }}{{ options.suffix }}.cs"
              - id: acme/audit/readme
                path: readme.sbn
                output: docs/audit.md
                ownership: once
            """,
            ("entry.sbn", "namespace {{ layout.domain.namespace }}.Audit;\n// {{ entity.name }} in {{ feature.name }} ({{ solution.persistence }}, {{ solution.architecture }}), {{ kebab entity.name }}\n"),
            ("readme.sbn", "# {{ solution.name }} audit\n"));

        var files = GenerationRunner.Produce(Model(), Packs((folder, new Dictionary<string, string> { ["suffix"] = "Trail" })));
        var entry = Assert.Single(files, f => f.RelativePath.StartsWith("src/Shop.Domain/Audit/"));
        Assert.Equal("src/Shop.Domain/Audit/ProductTrail.cs", entry.RelativePath);
        Assert.Equal("namespace Shop.Domain.Audit;\n// Product in Products (in-memory, clean-architecture), product\n", entry.Content);
        Assert.Equal(new[] { "acme/audit" }, entry.Packs);
        Assert.False(entry.WriteOnce);

        var readme = Assert.Single(files, f => f.RelativePath == "docs/audit.md");
        Assert.True(readme.WriteOnce);

        var off = GenerationRunner.Produce(Model(), Packs((folder, new Dictionary<string, string> { ["enabled"] = "false" })));
        Assert.DoesNotContain(off, f => f.RelativePath.Contains("/Audit/"));
    }

    [Fact]
    public void UnknownVariable_FailsWithPackFileLineAndElement()
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("typo", "id: acme/typo\nversion: 1.0.0\ntemplates:\n  - override: shared/validator\n    path: v.sbn",
            ("v.sbn", "line one\n{{ validator_nme }}"));

        var ex = Assert.Throws<TemplateRenderException>(() => GenerationRunner.Produce(Model(), Packs((folder, null))));
        Assert.Contains("acme/typo 1.0.0", ex.Message);
        Assert.Contains("v.sbn", ex.Message);
        Assert.Contains("line 2", ex.Message);
        Assert.Contains("validator_nme", ex.Message);
        Assert.Contains("command CreateProduct in feature Products", ex.Message);
    }

    [Fact]
    public void UnknownMember_IsAnErrorToo()
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("member", "id: acme/member\nversion: 1.0.0\ntemplates:\n  - id: acme/member/x\n    path: x.sbn\n    for: entity\n    output: x/{{ entity.name }}.cs",
            ("x.sbn", "{{ entity.nme }}"));

        var ex = Assert.Throws<TemplateRenderException>(() => GenerationRunner.Produce(Model(), Packs((folder, null))));
        Assert.Contains("nme", ex.Message);
        Assert.Contains("entity Product in feature Products", ex.Message);
    }

    [Fact]
    public void SyntaxError_StopsBeforeAnythingRenders()
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("syntax", "id: acme/syntax\nversion: 1.0.0\ntemplates:\n  - override: shared/validator\n    path: v.sbn",
            ("v.sbn", "{{ if }}"));

        Assert.Contains("doesn't parse", Assert.Single(Errors(folder)));
    }

    [Fact]
    public void OverrideOrFillOfAnUnknownId_ListsThePublicIds()
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("bad", "id: acme/bad\nversion: 1.0.0\ntemplates:\n  - override: shared/validatr\n    path: v.sbn\n  - fill: handler.after\n    path: v.sbn",
            ("v.sbn", "x"));

        var errors = string.Join("\n", Errors(folder));
        Assert.Contains("override 'shared/validatr' isn't a public template. Public templates:", errors);
        Assert.Contains("shared/validator", errors);
        Assert.Contains("fill 'handler.after' isn't a public hook. Public hooks:", errors);
        Assert.Contains("handler.before-body", errors);
    }

    [Fact]
    public void PrivateTemplateOfAnotherPack_CannotBeOverridden()
    {
        using var workspace = new PackWorkspace();
        var first = workspace.Pack("one", "id: acme/one\nversion: 1.0.0\ntemplates:\n  - id: acme/one/x\n    path: x.sbn\n    output: x.txt\n    public: false", ("x.sbn", "x"));
        var second = workspace.Pack("two", "id: acme/two\nversion: 1.0.0\nextends: acme/one\ntemplates:\n  - override: acme/one/x\n    path: x.sbn", ("x.sbn", "y"));

        Assert.Contains("override 'acme/one/x' isn't a public template", string.Join("\n", Errors(first, second)));
    }

    [Fact]
    public void PublicTemplateOfAnEarlierPack_CanBeOverridden()
    {
        using var workspace = new PackWorkspace();
        var first = workspace.Pack("one", "id: acme/one\nversion: 1.2.0\ntemplates:\n  - id: acme/one/x\n    path: x.sbn\n    output: x.txt", ("x.sbn", "one"));
        var second = workspace.Pack("two", "id: acme/two\nversion: 1.0.0\nextends: { id: acme/one, version: ^1.0 }\ntemplates:\n  - override: acme/one/x\n    path: x.sbn", ("x.sbn", "two"));

        var file = Assert.Single(GenerationRunner.Produce(Model(), Packs((first, null), (second, null))), f => f.RelativePath == "x.txt");
        Assert.Equal("two", file.Content);
    }

    [Fact]
    public void EngineBaseAndOptionChecks_StopTheRun()
    {
        using var workspace = new PackWorkspace();
        var future = workspace.Pack("future", "id: acme/future\nversion: 1.0.0\nengine: \">=2.0\"");
        var orphan = workspace.Pack("orphan", "id: acme/orphan\nversion: 1.0.0\nextends: acme/missing");
        var oldBase = workspace.Pack("old", "id: acme/old\nversion: 1.0.0\nextends: { id: dotnet-api, version: ^2.0 }");
        var options = workspace.Pack("opts", "id: acme/opts\nversion: 1.0.0\noptions:\n  level: { values: [low, high] }");

        Assert.Contains("needs engine >=2.0", Assert.Single(Errors(future)));
        Assert.Contains("extends 'acme/missing', which isn't loaded before it", Assert.Single(Errors(orphan)));
        Assert.Contains("works with dotnet-api ^2.0", Assert.Single(Errors(oldBase)));

        var (_, unknown) = PackSet.Resolve(new[] { new PackSpec(options, null, new Dictionary<string, string> { ["levle"] = "x" }) }, "/", "/", null);
        Assert.Contains("option 'levle' isn't one this pack has. Its options: level.", Assert.Single(unknown));
        var (_, badValue) = PackSet.Resolve(new[] { new PackSpec(options, null, new Dictionary<string, string> { ["level"] = "mid" }) }, "/", "/", null);
        Assert.Contains("'mid' should be one of: low, high", Assert.Single(badValue));
    }

    [Fact]
    public void AddedFile_OnABuiltInPath_OrTwiceOnOnePath_StopsTheRun()
    {
        using var workspace = new PackWorkspace();
        var clash = workspace.Pack("clash", "id: acme/clash\nversion: 1.0.0\ntemplates:\n  - id: acme/clash/x\n    path: x.sbn\n    output: src/Shop.Application/Features/Products/CreateProduct/CreateProductValidator.cs", ("x.sbn", "x"));
        var twice = workspace.Pack("twice", "id: acme/twice\nversion: 1.0.0\ntemplates:\n  - id: acme/twice/x\n    path: x.sbn\n    for: entity\n    output: same.cs", ("x.sbn", "x"));
        var outside = workspace.Pack("outside", "id: acme/outside\nversion: 1.0.0\ntemplates:\n  - id: acme/outside/x\n    path: x.sbn\n    output: ../escape.cs", ("x.sbn", "x"));

        Assert.Contains("which the built-in templates already write", Assert.Throws<TemplateRenderException>(() => GenerationRunner.Produce(Model(), Packs((clash, null)))).Message);
        Assert.Contains("same.cs is written by two templates", Assert.Throws<TemplateRenderException>(() => GenerationRunner.Produce(Model(), Packs((twice, null)))).Message);
        Assert.Contains("isn't a path inside the solution", Assert.Throws<TemplateRenderException>(() => GenerationRunner.Produce(Model(), Packs((outside, null)))).Message);
    }

    [Fact]
    public void BuiltInPack_HasEveryHookInItsTemplates()
    {
        var all = string.Join("\n", BuiltInPack.Text.Values);
        foreach (var hook in BuiltInPack.Hooks.Keys)
        {
            Assert.Contains($"hook \"{hook}\"", all);
        }
    }

    [Fact]
    public void ModelWithoutPacks_SerializesAsBefore_AndPacksRoundTrip()
    {
        var model = Model();
        Assert.DoesNotContain("packs", ModelSerializer.Serialize(model));
        model.Packs = new List<PackReference> { new() { Source = "../packs/x", Options = new() { ["a"] = "1" } } };
        var read = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        Assert.Equal("../packs/x", read.Packs!.Single().Source);
        Assert.Equal("1", read.Packs!.Single().Options!["a"]);
        Assert.Null(read.Packs!.Single().Sha256);
    }

    [Fact]
    public void Spec_ReadsPacks_InBothForms_AndWritesThemBack()
    {
        const string yaml = """
            solution: Shop
            packs:
              - ../packs/short
              - source: https://example.com/acme-1.0.0.zip
                sha256: 0F355AEE20B594127F19F20BD38E153FD4B008AE2E4B7B9120B5C4E580DDFAB1
                options: { auditLog: false }
            features: []
            """;
        var loaded = SpecLoader.Load(yaml, SpecApplier.Vocabulary);
        Assert.True(loaded.Success, string.Join("\n", loaded.Errors));
        var packs = loaded.Spec!.Packs;
        Assert.Equal("../packs/short", packs[0].Source);
        Assert.Equal("0f355aee20b594127f19f20bd38e153fd4b008ae2e4b7b9120b5c4e580ddfab1", packs[1].Sha256);
        Assert.Equal("false", packs[1].Options!["auditLog"]);

        var written = SpecWriter.Write(loaded.Spec);
        var again = SpecLoader.Load(written, SpecApplier.Vocabulary);
        Assert.True(again.Success, written);
        Assert.Equal(packs.Select(p => (p.Source, p.Sha256)), again.Spec!.Packs.Select(p => (p.Source, p.Sha256)));
    }

    [Theory]
    [InlineData("packs:\n  - source: x\n    sha: abc", "unknown key 'sha'")]
    [InlineData("packs:\n  - source: x\n    sha256: abc", "should be a SHA-256")]
    [InlineData("packs:\n  - sha256: abc", "source")]
    public void Spec_RejectsBadPackEntries(string packs, string expected)
    {
        var loaded = SpecLoader.Load($"solution: Shop\n{packs}\n", SpecApplier.Vocabulary);
        Assert.False(loaded.Success);
        Assert.Contains(expected, string.Join("\n", loaded.Errors));
    }
}
