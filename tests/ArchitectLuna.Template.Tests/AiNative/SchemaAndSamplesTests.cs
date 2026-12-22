using System.Text.Json;
using System.Text.Json.Nodes;
using ArchitectLuna.Cli.Commands;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using Json.Schema;
using Xunit;
using YamlDotNet.RepresentationModel;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>
/// Sprint 2 stories 2.2 and 2.3 (docs/plans/008-ai-native-cli.md): the committed JSON Schema
/// matches the loader's definition, every sample is valid against both, invalid specs are
/// rejected by both, `spec init` writes a valid starter, and the JSON envelope has its documented shape.
/// </summary>
public sealed partial class SchemaAndSamplesTests
{
    internal static readonly string RepoRoot = FindRepoRoot();

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ArchitectLuna.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Repo root (ArchitectLuna.slnx) not found.");
    }

    internal static string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { RepoRoot }.Concat(parts).ToArray()));

    // Built once: JsonSchema.Net registers a schema by its $id and refuses to register it twice.
    private static readonly Lazy<JsonSchema> Schema = new(() => JsonSchema.FromText(Read("schema", SpecSchema.FileName)));

    private static JsonSchema CommittedSchema() => Schema.Value;

    [Fact]
    public void CommittedSchema_MatchesTheLoadersDefinition()
    {
        var expected = SpecSchema.Build(SpecApplier.Vocabulary);
        var committed = Read("schema", SpecSchema.FileName).Replace("\r\n", "\n");
        Assert.True(
            expected == committed,
            $"schema/{SpecSchema.FileName} is out of date. Refresh it with: architect-luna schema --output schema/{SpecSchema.FileName}");
    }

    public static IEnumerable<object[]> Samples() =>
        Directory.GetFiles(Path.Combine(RepoRoot, "samples"), "*.yaml", SearchOption.AllDirectories)
            // Files under features/ are single features, checked together with the solution.yaml that includes them.
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}features{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(path => new object[] { Path.GetRelativePath(RepoRoot, path) });

    [Theory]
    [MemberData(nameof(Samples))]
    public void EverySample_LoadsBuildsAndMatchesTheSchema(string relativePath)
    {
        var path = Path.Combine(RepoRoot, relativePath);
        AssertBuilds(SpecLoader.LoadFile(path, SpecApplier.Vocabulary), relativePath);
        AssertMatchesSchema(ToJson(File.ReadAllText(path)), relativePath);

        // An included file is one entry of the schema's features list.
        var features = Path.Combine(Path.GetDirectoryName(path)!, "features");
        foreach (var file in Directory.Exists(features) ? Directory.GetFiles(features, "*.yaml", SearchOption.AllDirectories) : Array.Empty<string>())
        {
            AssertMatchesSchema(JsonDocument.Parse($$"""{"solution":"Shop","features":[{{ToJson(File.ReadAllText(file)).GetRawText()}}]}""").RootElement, file);
        }
    }

    [Theory]
    [InlineData("solution: Shop\nadaptor: mediator\n")]
    [InlineData("solution: Shop\npersistence: mongo\n")]
    [InlineData("solution: 9Shop\n")]
    [InlineData("adapter: mediator\n")]
    [InlineData("solution: Shop\nfeatures:\n  - name: Orders\n    entities:\n      - name: Order\n        feilds: [Total: decimal]\n")]
    [InlineData("solution: Shop\nfeatures:\n  - name: Orders\n    commands:\n      - name: Purge\n        kind: archive\n")]
    [InlineData("solution: Shop\nfeatures:\n  - name: Orders\n    entities:\n      - name: Order\n        fields:\n          - name: Total\n")]
    public void InvalidSpecs_AreRejectedByBothTheLoaderAndTheSchema(string yaml)
    {
        Assert.False(SpecLoader.Load(yaml, SpecApplier.Vocabulary).Success);
        Assert.False(CommittedSchema().Evaluate(ToJson(yaml)).IsValid, "the schema accepted a spec the loader rejects");
    }

    [Theory]
    [InlineData(null, null, null, null)]
    [InlineData("wolverine", "efcore-postgres", "vertical-slice", "controllers")]
    [InlineData("mediator", "marten", "clean-architecture", "minimal-api")]
    public void SpecInitStarter_IsAValidSpecWithTheEditorHint(string? adapter, string? persistence, string? architecture, string? apiStyle)
    {
        var starter = SpecInitCommand.Starter("Shop", adapter, persistence, architecture, apiStyle, writeSchemaHint: true);

        Assert.StartsWith(SpecSchema.EditorHint(), starter);
        Assert.True(CommittedSchema().Evaluate(ToJson(starter)).IsValid);
        AssertValidSpec("solution: Shop\nfeatures:\n  - " + SpecInitCommand.ExampleFeature.Replace("\n", "\n    "), "spec init example feature");
        var spec = SpecInitCommand.CheckStarter(starter).Spec!;
        Assert.Equal(adapter ?? "mediator", spec.Adapter);
        Assert.Equal(persistence ?? "in-memory", spec.Persistence);
    }

    [Fact]
    public void JsonEnvelope_AndDiagnostics_HaveTheDocumentedShape()
    {
        var json = CliOutput.Envelope("validate", ExitCodes.InvalidSpec);
        json["errors"] = CliOutput.Diagnostics(new[]
        {
            new SpecDiagnostic(SpecErrorCodes.UnknownKey, "unknown key 'feilds'.", "features[0].entities[0]", 9, 9, "fields"),
            new SpecDiagnostic(CliErrorCodes.SpecNotFound, "Spec file 'x.yaml' was not found."),
        });

        var parsed = JsonNode.Parse(CliOutput.ToJson(json))!;
        Assert.Equal("validate", parsed["command"]!.GetValue<string>());
        Assert.False(parsed["ok"]!.GetValue<bool>());
        Assert.Equal(1, parsed["exitCode"]!.GetValue<int>());
        var first = parsed["errors"]![0]!;
        Assert.Equal(("unknown-key", "features[0].entities[0]", 9, 9, "fields"), (first["code"]!.GetValue<string>(), first["path"]!.GetValue<string>(), first["line"]!.GetValue<int>(), first["column"]!.GetValue<int>(), first["suggestion"]!.GetValue<string>()));
        Assert.Equal("features[0].entities[0] (line 9): unknown key 'feilds'. Did you mean 'fields'?", first["text"]!.GetValue<string>());
        Assert.Null(parsed["errors"]![1]!["line"]);
    }

    internal static void AssertValidSpec(string yaml, string name)
    {
        AssertBuilds(SpecLoader.Load(yaml, SpecApplier.Vocabulary), name);
        AssertMatchesSchema(ToJson(yaml), name);
    }

    private static void AssertBuilds(SpecLoadResult loaded, string name)
    {
        Assert.True(loaded.Success, $"{name} doesn't load:\n{string.Join("\n", loaded.Errors)}");
        var built = SpecModelBuilder.Build(loaded.Spec!, ArchitectLuna.Cli.Adapters.PersistenceRegistry.ParseProvider(loaded.Spec!.Persistence));
        Assert.True(built.Success, $"{name} describes an invalid model:\n{string.Join("\n", built.Errors)}");
    }

    private static void AssertMatchesSchema(JsonElement json, string name)
    {
        var result = CommittedSchema().Evaluate(json, new EvaluationOptions { OutputFormat = OutputFormat.List });
        Assert.True(result.IsValid, $"{name} doesn't match the JSON Schema:\n{JsonSerializer.Serialize(result)}");
    }

    /// <summary>YAML to JSON as the YAML language server sees it (YAML 1.2 core schema for plain scalars).</summary>
    private static JsonElement ToJson(string yaml)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(yaml));
        var node = Convert(stream.Documents[0].RootNode);
        return JsonDocument.Parse(node?.ToJsonString() ?? "null").RootElement;
    }

    private static JsonNode? Convert(YamlNode node) => node switch
    {
        YamlMappingNode map => new JsonObject(map.Children.Select(kv => KeyValuePair.Create(((YamlScalarNode)kv.Key).Value!, Convert(kv.Value)))),
        YamlSequenceNode seq => new JsonArray(seq.Children.Select(Convert).ToArray()),
        YamlScalarNode scalar when scalar.Style is YamlDotNet.Core.ScalarStyle.Plain => Plain(scalar.Value),
        YamlScalarNode scalar => JsonValue.Create(scalar.Value),
        _ => null,
    };

    private static JsonNode? Plain(string? value) => value switch
    {
        null or "" or "~" or "null" => null,
        "true" => JsonValue.Create(true),
        "false" => JsonValue.Create(false),
        _ when long.TryParse(value, out var number) => JsonValue.Create(number),
        _ => JsonValue.Create(value),
    };

}
