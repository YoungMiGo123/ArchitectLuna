using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace ArchitectLuna.Core.Spec;

/// <summary>Where in the spec a pack's key may be written (docs/plans/024-pattern-packs.md).</summary>
public enum SpecLevel
{
    Solution,
    Feature,
    Entity,
    Command,
    Query,
}

/// <summary>
/// One pack key written in the spec, such as <c>luna-saga/sagas:</c> on a feature (story 14.10): the
/// element it is on, its value as JSON, and where each part of the value was written, so a check
/// against the pack's schema can name a line.
/// </summary>
public sealed record SpecExtensionUse(
    SpecLevel Level,
    string OwnerPath,
    string OwnerName,
    string Key,
    JsonNode? Value,
    int Line,
    int Column,
    IReadOnlyDictionary<string, (int Line, int Column)> Positions)
{
    /// <summary>The spec path of the key itself, such as <c>features[0].luna-saga/sagas</c>.</summary>
    public string Path => OwnerPath.Length == 0 ? Key : $"{OwnerPath}.{Key}";

    /// <summary>The line and column of a value inside the key (a JSON pointer such as <c>/0/steps/1</c>), or the key's.</summary>
    public (int Line, int Column) At(string pointer)
    {
        for (var p = pointer; ; p = p[..p.LastIndexOf('/')])
        {
            if (Positions.TryGetValue(p, out var place))
            {
                return place;
            }

            if (p.Length == 0)
            {
                return (Line, Column);
            }
        }
    }
}

/// <summary>
/// The spec side of pack keys (story 14.10). A key with a '/' in it belongs to a pack: everything
/// before its last '/' is the pack's id, the rest is the key's name (<c>luna-saga/sagas</c>). The
/// loader keeps such keys as JSON for the pack's schema to check, instead of calling them unknown.
/// </summary>
public static partial class SpecExtensions
{
    /// <summary>True for a key that names a pack's key (<c>pack-id/name</c>).</summary>
    public static bool IsPackKey(string? key) => key is not null && PackKeyPattern().IsMatch(key);

    /// <summary>The pack id part of a pack key: <c>luna-saga</c> for <c>luna-saga/sagas</c>.</summary>
    public static string PackIdOf(string key) => key[..key.LastIndexOf('/')];

    [GeneratedRegex("^[a-z0-9][a-z0-9.-]*(/[a-z0-9][a-z0-9.-]*)*/[a-z][a-zA-Z0-9-]*$")]
    private static partial Regex PackKeyPattern();

    /// <summary>A YAML value as JSON: plain scalars that read as a number, true, false or null become those; anything quoted stays text.</summary>
    public static JsonNode? ToJson(YamlNode node, Dictionary<string, (int Line, int Column)> positions, string pointer = "")
    {
        positions[pointer] = ((int)node.Start.Line, (int)node.Start.Column);
        switch (node)
        {
            case YamlMappingNode map:
                var obj = new JsonObject();
                foreach (var (key, value) in map.Children)
                {
                    var name = (key as YamlScalarNode)?.Value ?? string.Empty;
                    obj[name] = ToJson(value, positions, $"{pointer}/{Escape(name)}");
                }

                return obj;
            case YamlSequenceNode sequence:
                var array = new JsonArray();
                for (var i = 0; i < sequence.Children.Count; i++)
                {
                    array.Add(ToJson(sequence.Children[i], positions, $"{pointer}/{i}"));
                }

                return array;
            case YamlScalarNode scalar:
                var text = scalar.Value ?? string.Empty;
                if (scalar.Style != ScalarStyle.Plain)
                {
                    return JsonValue.Create(text);
                }

                return text switch
                {
                    "" or "~" or "null" or "Null" or "NULL" => null,
                    "true" or "True" or "TRUE" => JsonValue.Create(true),
                    "false" or "False" or "FALSE" => JsonValue.Create(false),
                    _ when long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole) => JsonValue.Create(whole),
                    _ when decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) && text.Contains('.') => JsonValue.Create(number),
                    _ => JsonValue.Create(text),
                };
            default:
                return null;
        }
    }

    /// <summary>A JSON pointer step for a key (RFC 6901: '~' and '/' escaped).</summary>
    public static string Escape(string name) => name.Replace("~", "~0").Replace("/", "~1");

    /// <summary>The compact JSON text a model keeps for a key's value.</summary>
    public static string ToText(JsonNode? value) => value?.ToJsonString(new JsonSerializerOptions { WriteIndented = false }) ?? "null";

    /// <summary>A model's kept text back as JSON.</summary>
    public static JsonNode? Parse(string text) => JsonNode.Parse(text);

    /// <summary>The model's form of a spec element's pack keys: compact JSON per key, or null for none.</summary>
    public static Dictionary<string, string>? ToModel(IReadOnlyDictionary<string, JsonNode?>? extensions) =>
        extensions is not { Count: > 0 }
            ? null
            : extensions.ToDictionary(kv => kv.Key, kv => ToText(kv.Value), StringComparer.Ordinal);

    /// <summary>The spec's form of a model element's pack keys (for <c>spec export</c>).</summary>
    public static IReadOnlyDictionary<string, JsonNode?>? FromModel(IReadOnlyDictionary<string, string>? extensions) =>
        extensions is not { Count: > 0 }
            ? null
            : extensions.ToDictionary(kv => kv.Key, kv => Parse(kv.Value), StringComparer.Ordinal);
}
