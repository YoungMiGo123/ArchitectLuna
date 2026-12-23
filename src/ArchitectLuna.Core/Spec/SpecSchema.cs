using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// Builds the JSON Schema (draft 2020-12) for spec files from <see cref="SpecDefinition"/> (keys and
/// descriptions) and a <see cref="SpecVocabulary"/> (option values and defaults). The repo ships the
/// result as <c>schema/architect-luna.spec.schema.json</c>; `architect-luna schema` prints it; editors
/// with the YAML language server use it for autocomplete and hover help. A Core test fails when
/// the committed file and this builder disagree.
/// </summary>
public static class SpecSchema
{
    public const string FileName = "architect-luna.spec.schema.json";

    public const string SchemaId = "https://github.com/YoungMiGo123/ArchitectLuna/blob/master/schema/architect-luna.spec.schema.json";

    /// <summary>The first line of a spec that points the YAML language server at a schema file next to it.</summary>
    public static string EditorHint(string schemaPath = "./" + FileName) => $"# yaml-language-server: $schema={schemaPath}";

    private const string IdentifierPattern = "^[A-Za-z_][A-Za-z0-9_]*$";

    public static string Build(SpecVocabulary vocabulary)
    {
        var options = new Dictionary<string, SpecOption>(StringComparer.Ordinal)
        {
            ["adapter"] = vocabulary.Adapter,
            ["persistence"] = vocabulary.Persistence,
            ["architecture"] = SpecVocabulary.Architecture,
            ["apiStyle"] = SpecVocabulary.ApiStyle,
            ["framework"] = vocabulary.Framework,
            ["solutionFormat"] = vocabulary.SolutionFormat,
        };

        var rootProperties = new JsonObject();
        foreach (var key in SpecDefinition.Root)
        {
            rootProperties[key.Name] = key.Name switch
            {
                "solution" => Described(Ref("identifier"), key),
                "database" => Described(MappingOf(SpecDefinition.Database, k => Option(SpecVocabulary.DatabaseApplyMode, k), nullable: true), key),
                "apiVersion" => Described(new JsonObject
                {
                    ["anyOf"] = new JsonArray(new JsonObject { ["type"] = "integer", ["minimum"] = 1 }, new JsonObject { ["const"] = "none" }),
                    ["default"] = SolutionSpec.DefaultApiVersion,
                }, key),
                "include" => Described(new JsonObject { ["anyOf"] = new JsonArray(NonEmptyString(), ListOf(NonEmptyString())) }, key),
                "features" => Described(ListOf(Ref("feature")), key),
                "packs" => Described(ListOf(new JsonObject { ["anyOf"] = new JsonArray(NonEmptyString(), Ref("pack")) }), key),
                _ => Option(options[key.Name], key),
            };
        }

        var schema = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["$id"] = SchemaId,
            ["title"] = "ArchitectLuna solution spec",
            ["description"] = "One YAML file that describes a whole .NET API solution. Build or update it with 'architect-luna apply <spec>'; check it with 'architect-luna validate <spec>'.",
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = Required(SpecDefinition.Root),
            ["properties"] = rootProperties,
            ["patternProperties"] = PackKeys(),
            ["$defs"] = new JsonObject
            {
                ["identifier"] = new JsonObject
                {
                    ["type"] = "string",
                    ["pattern"] = IdentifierPattern,
                    ["description"] = "A C# name: letters, digits and '_', not starting with a digit.",
                },
                ["typeName"] = new JsonObject
                {
                    ["description"] = "A C# type. Common types are suggested; any C# type is accepted.",
                    ["anyOf"] = new JsonArray(
                        new JsonObject { ["enum"] = Strings(SpecDefinition.CommonTypes) },
                        new JsonObject { ["type"] = "string", ["minLength"] = 1 }),
                },
                ["rule"] = new JsonObject
                {
                    ["type"] = "string",
                    ["minLength"] = 1,
                    ["description"] = "A FluentValidation rule expression.",
                    ["examples"] = Strings(SpecDefinition.RuleExamples),
                },
                ["pack"] = MappingOf(SpecDefinition.Pack, k => k.Name switch
                {
                    "source" or "ref" or "version" or "feed" or "path" => Described(NonEmptyString(), k),
                    "sha256" => Described(new JsonObject { ["type"] = "string", ["pattern"] = "^[0-9a-fA-F]{64}$" }, k),
                    _ => Described(new JsonObject
                    {
                        ["type"] = "object",
                        ["additionalProperties"] = new JsonObject { ["type"] = new JsonArray("string", "boolean", "number") },
                    }, k),
                }),
                ["feature"] = WithPackKeys(MappingOf(SpecDefinition.Feature, k => k.Name switch
                {
                    "module" or "name" => Described(Ref("identifier"), k),
                    "entities" => Described(ListOf(Ref("entity")), k),
                    "commands" => Described(ListOf(Ref("command")), k),
                    _ => Described(ListOf(Ref("query")), k),
                })),
                ["entity"] = WithPackKeys(MappingOf(SpecDefinition.Entity, k => k.Name switch
                {
                    "name" or "renamedFrom" => Described(Ref("identifier"), k),
                    "behaviours" => Described(ListOf(new JsonObject { ["enum"] = Strings(Model.EntityBehaviours.Names) }), k),
                    "noOverlap" => Described(MappingOf(SpecDefinition.NoOverlap, o => o.Name == "endTaken" ? Described(new JsonObject { ["type"] = "boolean" }, o) : Described(Ref("identifier"), o)), k),
                    _ => Described(ListOf(Ref("entityField")), k),
                })),
                ["entityField"] = Field(SpecDefinition.EntityField, "An entity's field: 'Name: Type' (shorthand), \"Name:Type\", or a mapping with name, type, values, default, rules, readOnly, references, unique, index and renamedFrom."),
                ["field"] = Field(SpecDefinition.Field, "A field: 'Name: Type' (shorthand), \"Name:Type\", or a mapping with name, type, values, default and rules."),
                ["param"] = Field(SpecDefinition.Param, "A parameter: 'Name: Type' (shorthand), \"Name:Type\", or a mapping with name, type and rules."),
                ["resultField"] = Field(SpecDefinition.ResultField, "A returned field: 'Name: Type' (shorthand), \"Name:Type\", or a mapping with name and type."),
                ["command"] = WithPackKeys(MappingOf(SpecDefinition.Command, k => k.Name switch
                {
                    "name" => Described(Ref("identifier"), k),
                    "kind" => Option(new SpecOption(SpecVocabulary.CommandKinds, "create"), k),
                    "fields" => Described(ListOf(Ref("field")), k),
                    "returns" => Described(new JsonObject { ["anyOf"] = new JsonArray(Ref("identifier"), ListOf(Ref("resultField"))) }, k),
                    "collection" => Described(new JsonObject { ["type"] = "boolean" }, k),
                    _ => Described(new JsonObject { ["type"] = "string", ["pattern"] = "^/" }, k),
                })),
                ["query"] = WithPackKeys(MappingOf(SpecDefinition.Query, k => k.Name switch
                {
                    "name" => Described(Ref("identifier"), k),
                    "params" => Described(ListOf(Ref("param")), k),
                    "returns" => Described(new JsonObject { ["anyOf"] = new JsonArray(Ref("identifier"), ListOf(Ref("resultField"))) }, k),
                    "collection" or "paged" => Described(new JsonObject { ["type"] = "boolean" }, k),
                    _ => Described(new JsonObject { ["type"] = "string", ["pattern"] = "^/" }, k),
                })),
            },
        };

        return schema.ToJsonString(new JsonSerializerOptions
        {
            WriteIndented = true,
            NewLine = "\n",
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        }) + "\n";
    }

    /// <summary>The three accepted field forms, matching <c>SpecLoader.ReadField</c>.</summary>
    private static JsonObject Field(IReadOnlyList<SpecKey> longFormKeys, string description)
    {
        var longForm = MappingOf(longFormKeys, k => k.Name switch
        {
            "name" => Described(Ref("identifier"), k),
            "type" => Described(Ref("typeName"), k),
            "values" => Described(ListOf(Ref("identifier"), nullable: false), k),
            "default" => Described(new JsonObject { ["type"] = Strings(new[] { "string", "number", "boolean" }) }, k),
            "references" or "renamedFrom" => Described(Ref("identifier"), k),
            "readOnly" or "unique" or "index" => Described(new JsonObject { ["type"] = "boolean" }, k),
            _ => Described(new JsonObject { ["anyOf"] = new JsonArray(Ref("rule"), ListOf(Ref("rule"), nullable: false)) }, k),
        });

        return new JsonObject
        {
            ["description"] = description,
            ["anyOf"] = new JsonArray(
                new JsonObject
                {
                    ["type"] = "object",
                    ["description"] = "Shorthand: 'Name: Type'.",
                    ["minProperties"] = 1,
                    ["maxProperties"] = 1,
                    ["propertyNames"] = new JsonObject
                    {
                        ["pattern"] = IdentifierPattern,
                        ["not"] = new JsonObject { ["enum"] = Strings(SpecDefinition.Names(longFormKeys)) },
                    },
                    ["additionalProperties"] = Ref("typeName"),
                },
                new JsonObject
                {
                    ["type"] = "string",
                    ["description"] = "Shorthand: \"Name:Type\".",
                    ["pattern"] = @"^\s*[A-Za-z_][A-Za-z0-9_]*\s*:\s*\S",
                },
                longForm),
        };
    }

    private static JsonObject MappingOf(IReadOnlyList<SpecKey> keys, Func<SpecKey, JsonNode> property, bool nullable = false)
    {
        var properties = new JsonObject();
        foreach (var key in keys)
        {
            properties[key.Name] = property(key);
        }

        var mapping = new JsonObject
        {
            ["type"] = nullable ? new JsonArray("object", "null") : "object",
            ["additionalProperties"] = false,
        };
        var required = Required(keys);
        if (required.Count > 0)
        {
            mapping["required"] = required;
        }

        mapping["properties"] = properties;
        return mapping;
    }

    /// <summary>Pack keys (<c>pack-id/name</c>): any value here; 'validate' checks each against its pack's schema (docs/plans/024-pattern-packs.md).</summary>
    private static JsonObject PackKeys() => new()
    {
        [PackKeyPattern] = new JsonObject
        {
            ["description"] = "A key a pack adds, such as luna-saga/sagas: written as <pack id>/<name>. 'architect-luna validate' checks it against the pack's own schema.",
        },
    };

    private const string PackKeyPattern = "^[a-z0-9][a-z0-9.-]*(/[a-z0-9][a-z0-9.-]*)*/[a-z][a-zA-Z0-9-]*$";

    private static JsonObject WithPackKeys(JsonObject mapping)
    {
        mapping["patternProperties"] = PackKeys();
        return mapping;
    }

    private static JsonObject Option(SpecOption option, SpecKey key) => new()
    {
        ["description"] = $"{key.Description} Default: {option.Default}.",
        ["enum"] = Strings(option.Allowed),
        ["default"] = option.Default,
    };

    /// <summary>A list; empty lists may be written as a bare key (YAML null), as the loader allows.</summary>
    private static JsonObject ListOf(JsonNode items, bool nullable = true) => new()
    {
        ["type"] = nullable ? new JsonArray("array", "null") : "array",
        ["items"] = items,
    };

    private static JsonObject NonEmptyString() => new() { ["type"] = "string", ["minLength"] = 1 };

    private static JsonObject Ref(string name) => new() { ["$ref"] = $"#/$defs/{name}" };

    private static JsonObject Described(JsonObject node, SpecKey key)
    {
        var described = new JsonObject { ["description"] = key.Description };
        foreach (var (name, value) in node.ToList())
        {
            node.Remove(name);
            described[name] = value;
        }

        return described;
    }

    private static JsonArray Required(IReadOnlyList<SpecKey> keys) => Strings(keys.Where(k => k.Required).Select(k => k.Name));

    private static JsonArray Strings(IEnumerable<string> values) => new(values.Select(v => (JsonNode)JsonValue.Create(v)!).ToArray());
}
