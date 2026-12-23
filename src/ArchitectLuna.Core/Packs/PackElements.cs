using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ArchitectLuna.Core.Spec;

namespace ArchitectLuna.Core.Packs;

/// <summary>
/// Checks the pack keys a spec uses (story 14.10, docs/plans/024-pattern-packs.md): each must be one
/// a listed pack declares, on the element it declares it for, with a value its schema accepts. Every
/// problem names the spec path and line, like the spec loader's own errors.
/// </summary>
public static class PackElements
{
    /// <summary>Every problem with <paramref name="uses"/>, given the packs the spec lists (the built-in pack declares no keys).</summary>
    public static IReadOnlyList<SpecDiagnostic> Check(IReadOnlyList<SpecExtensionUse> uses, IReadOnlyList<LoadedPack> packs)
    {
        var errors = new List<SpecDiagnostic>();
        var declared = packs.SelectMany(p => p.Manifest.Elements.Select(e => (Pack: p, Element: e))).ToList();
        foreach (var use in uses)
        {
            var packId = SpecExtensions.PackIdOf(use.Key);
            var pack = packs.FirstOrDefault(p => p.Id == packId);
            if (pack is null)
            {
                var listed = packs.Count == 0 ? "The spec lists no packs." : $"Packs listed: {string.Join(", ", packs.Select(p => p.Id))}.";
                errors.Add(new SpecDiagnostic(SpecErrorCodes.UnknownKey, $"'{use.Key}' is a key of pack '{packId}', which isn't in packs:. {listed}", use.Path, use.Line, use.Column,
                    SpecSuggestions.Closest(use.Key, declared.Select(d => d.Element.Key).ToArray())));
                continue;
            }

            var element = pack.Manifest.Elements.FirstOrDefault(e => e.Key == use.Key);
            if (element is null)
            {
                var keys = pack.Manifest.Elements.Select(e => e.Key).ToArray();
                var known = keys.Length == 0 ? "It adds no spec keys." : $"Its keys: {string.Join(", ", pack.Manifest.Elements.Select(e => $"{e.Key} (on a {Levels(e.On)})"))}.";
                errors.Add(new SpecDiagnostic(SpecErrorCodes.UnknownKey, $"pack {pack.DisplayName} has no key '{use.Key}'. {known}", use.Path, use.Line, use.Column, SpecSuggestions.Closest(use.Key, keys)));
                continue;
            }

            if (!element.On.Contains(use.Level))
            {
                errors.Add(new SpecDiagnostic(SpecErrorCodes.UnknownKey, $"'{use.Key}' goes on a {Levels(element.On)}, not on a {Level(use.Level)}.", use.Path, use.Line, use.Column));
                continue;
            }

            if (element.Schema is null)
            {
                continue;
            }

            var schema = SchemaOf(pack, element.Schema);
            foreach (var (pointer, code, message, suggestion) in ElementSchema.Validate(use.Value, schema.Node, schema.Root))
            {
                var (line, column) = use.At(pointer);
                errors.Add(new SpecDiagnostic(code, $"{use.Key}: {message}", use.Path + PathOf(pointer), line, column, suggestion));
            }
        }

        return errors;
    }

    /// <summary>
    /// Problems with the pack's own elements schema: it must be JSON, and each key's <c>schema</c>
    /// must point at a part of it. Called when the pack is loaded.
    /// </summary>
    public static IEnumerable<string> CheckSchema(PackManifest manifest, IReadOnlyDictionary<string, string> files)
    {
        if (manifest.ElementsSchema is not { } file || !files.TryGetValue(file, out var text))
        {
            yield break;
        }

        JsonNode? root;
        string? problem = null;
        try
        {
            root = JsonNode.Parse(text);
        }
        catch (JsonException ex)
        {
            root = null;
            problem = ex.Message;
        }

        if (root is null)
        {
            yield return $"{file}: not valid JSON{(problem is null ? "." : ": " + problem)}";
            yield break;
        }

        foreach (var element in manifest.Elements.Where(e => e.Schema is not null))
        {
            if (Resolve(root, element.Schema!) is null)
            {
                yield return $"{PackEngine.ManifestFileName}: elements.keys.{element.Name}.schema: '{element.Schema}' isn't a part of {file}.";
            }
        }
    }

    private static (JsonNode? Node, JsonNode Root) SchemaOf(LoadedPack pack, string pointer)
    {
        var root = JsonNode.Parse(pack.Files[pack.Manifest.ElementsSchema!])!;
        return (Resolve(root, pointer), root);
    }

    /// <summary>A JSON pointer reference (<c>#/$defs/saga</c>) inside <paramref name="root"/>; null when it isn't there.</summary>
    public static JsonNode? Resolve(JsonNode root, string reference)
    {
        var pointer = reference.StartsWith('#') ? reference[1..] : reference;
        var node = root;
        foreach (var raw in pointer.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var step = raw.Replace("~1", "/").Replace("~0", "~");
            node = node switch
            {
                JsonObject obj => obj.TryGetPropertyValue(step, out var child) ? child : null,
                JsonArray array when int.TryParse(step, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < array.Count => array[index],
                _ => null,
            };
            if (node is null)
            {
                return null;
            }
        }

        return node;
    }

    private static string Levels(IReadOnlyList<SpecLevel> levels) => string.Join(" or ", levels.Select(Level));

    private static string Level(SpecLevel level) => level switch
    {
        SpecLevel.Solution => "solution (the top of the spec)",
        _ => level.ToString().ToLowerInvariant(),
    };

    /// <summary><c>/0/steps/1</c> as a spec path suffix: <c>[0].steps[1]</c>.</summary>
    private static string PathOf(string pointer) =>
        string.Concat(pointer.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(step =>
            int.TryParse(step, NumberStyles.None, CultureInfo.InvariantCulture, out _) ? $"[{step}]" : "." + step.Replace("~1", "/").Replace("~0", "~")));
}

/// <summary>
/// The part of JSON Schema a pack's keys need: <c>type</c>, <c>properties</c>, <c>required</c>,
/// <c>additionalProperties</c>, <c>items</c>, <c>enum</c>, <c>const</c>, <c>pattern</c>, lengths, item
/// counts, <c>minimum</c>/<c>maximum</c>, <c>oneOf</c>/<c>anyOf</c> and local <c>$ref</c>. Anything else in a
/// schema (descriptions, defaults, examples) is left for editors. Errors carry the JSON pointer of the
/// value, a code from <see cref="SpecErrorCodes"/> and, for a misspelt key or value, the closest valid one.
/// </summary>
public static class ElementSchema
{
    public static IEnumerable<(string Pointer, string Code, string Message, string? Suggestion)> Validate(JsonNode? value, JsonNode? schema, JsonNode root)
    {
        var errors = new List<(string, string, string, string?)>();
        Check(value, schema, root, string.Empty, errors, depth: 0);
        return errors;
    }

    private static void Check(JsonNode? value, JsonNode? schema, JsonNode root, string pointer, List<(string, string, string, string?)> errors, int depth)
    {
        if (schema is not JsonObject s || depth > 64)
        {
            return; // true, {} or anything not an object accepts every value
        }

        if (s["$ref"]?.GetValue<string>() is { } reference)
        {
            Check(value, PackElements.Resolve(root, reference), root, pointer, errors, depth + 1);
        }

        var at = pointer.Length == 0 ? "the value" : $"'{Describe(pointer)}'";
        if (s["oneOf"] is JsonArray oneOf || s["anyOf"] is JsonArray)
        {
            var options = (JsonArray)(s["oneOf"] ?? s["anyOf"])!;
            var attempts = options.Select(option =>
            {
                var found = new List<(string, string, string, string?)>();
                Check(value, option, root, pointer, found, depth + 1);
                return found;
            }).ToList();
            if (attempts.All(a => a.Count > 0))
            {
                // The closest option's problems say the most.
                errors.AddRange(attempts.OrderBy(a => a.Count).First());
            }
        }

        if (s["type"] is { } typeNode)
        {
            var types = typeNode is JsonArray list ? list.Select(t => t!.GetValue<string>()).ToList() : new List<string> { typeNode.GetValue<string>() };
            if (!types.Any(t => Is(value, t)))
            {
                errors.Add((pointer, SpecErrorCodes.WrongShape, $"{at} should be {string.Join(" or ", types.Select(Article))}, not {Article(TypeOf(value))}.", null));
                return;
            }
        }

        if (s["const"] is { } constant && !JsonNode.DeepEquals(constant, value))
        {
            errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} should be {constant.ToJsonString()}.", null));
        }

        if (s["enum"] is JsonArray allowed && !allowed.Any(a => JsonNode.DeepEquals(a, value)))
        {
            var names = allowed.Select(a => a is JsonValue v && v.TryGetValue<string>(out var text) ? text : a?.ToJsonString() ?? "null").ToArray();
            errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} is {Show(value)}; allowed: {string.Join(", ", names)}.", value is JsonValue jv && jv.TryGetValue<string>(out var given) ? SpecSuggestions.Closest(given, names) : null));
        }

        switch (value)
        {
            case JsonObject obj:
                var properties = s["properties"] as JsonObject;
                if (s["required"] is JsonArray required)
                {
                    foreach (var name in required.Select(r => r!.GetValue<string>()).Where(name => !obj.ContainsKey(name)))
                    {
                        errors.Add((pointer, SpecErrorCodes.Required, $"'{name}' is required{(pointer.Length == 0 ? string.Empty : $" in {at}")}.", null));
                    }
                }

                if (s["minProperties"]?.GetValue<int>() is { } minProperties && obj.Count < minProperties)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} needs at least {minProperties} key{(minProperties == 1 ? string.Empty : "s")}.", null));
                }

                if (s["maxProperties"]?.GetValue<int>() is { } maxProperties && obj.Count > maxProperties)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} takes at most {maxProperties} key{(maxProperties == 1 ? string.Empty : "s")}.", null));
                }

                if (s["propertyNames"] is { } names)
                {
                    foreach (var name in obj.Select(p => p.Key))
                    {
                        var found = new List<(string, string, string, string?)>();
                        Check(JsonValue.Create(name), names, root, $"{pointer}/{SpecExtensions.Escape(name)}", found, depth + 1);
                        errors.AddRange(found.Select(f => (f.Item1, f.Item2, $"the key {f.Item3.Replace($"'{Describe($"{pointer}/{SpecExtensions.Escape(name)}")}'", $"'{name}'")}", f.Item4)));
                    }
                }

                foreach (var (name, child) in obj)
                {
                    var childPointer = $"{pointer}/{SpecExtensions.Escape(name)}";
                    if (properties is not null && properties.TryGetPropertyValue(name, out var childSchema))
                    {
                        Check(child, childSchema, root, childPointer, errors, depth + 1);
                    }
                    else if (s["additionalProperties"] is { } additional)
                    {
                        if (additional is JsonValue flag && flag.TryGetValue<bool>(out var allowedFlag))
                        {
                            if (!allowedFlag)
                            {
                                var known = properties?.Select(p => p.Key).ToArray() ?? Array.Empty<string>();
                                errors.Add((childPointer, SpecErrorCodes.UnknownKey, $"unknown key '{name}'. Allowed keys: {(known.Length == 0 ? "none" : string.Join(", ", known))}.", SpecSuggestions.Closest(name, known)));
                            }
                        }
                        else
                        {
                            Check(child, additional, root, childPointer, errors, depth + 1);
                        }
                    }
                }

                break;
            case JsonArray array:
                if (s["minItems"]?.GetValue<int>() is { } min && array.Count < min)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} needs at least {min} item{(min == 1 ? string.Empty : "s")}.", null));
                }

                if (s["maxItems"]?.GetValue<int>() is { } max && array.Count > max)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} takes at most {max} item{(max == 1 ? string.Empty : "s")}.", null));
                }

                if (s["items"] is { } items)
                {
                    for (var i = 0; i < array.Count; i++)
                    {
                        Check(array[i], items, root, $"{pointer}/{i}", errors, depth + 1);
                    }
                }

                if (s["uniqueItems"] is JsonValue unique && unique.TryGetValue<bool>(out var mustBeUnique) && mustBeUnique)
                {
                    for (var i = 0; i < array.Count; i++)
                    {
                        if (array.Take(i).Any(earlier => JsonNode.DeepEquals(earlier, array[i])))
                        {
                            errors.Add(($"{pointer}/{i}", SpecErrorCodes.InvalidValue, $"{Show(array[i])} is listed more than once.", null));
                        }
                    }
                }

                break;
            case JsonValue scalar when scalar.TryGetValue<string>(out var text):
                if (s["minLength"]?.GetValue<int>() is { } minLength && text.Length < minLength)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} should be at least {minLength} character{(minLength == 1 ? string.Empty : "s")} long.", null));
                }

                if (s["maxLength"]?.GetValue<int>() is { } maxLength && text.Length > maxLength)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} should be at most {maxLength} characters long.", null));
                }

                if (s["pattern"]?.GetValue<string>() is { } pattern && !Regex.IsMatch(text, pattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
                {
                    var hint = s["x-pattern-hint"]?.GetValue<string>() ?? $"match {pattern}";
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} is '{text}', which should {hint}.", null));
                }

                break;
            case JsonValue number when Number(number) is { } n:
                if (s["minimum"] is JsonValue minimum && Number(minimum) is { } lowest && n < lowest)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} is {n.ToString(CultureInfo.InvariantCulture)}; the least it can be is {lowest.ToString(CultureInfo.InvariantCulture)}.", null));
                }

                if (s["maximum"] is JsonValue maximum && Number(maximum) is { } highest && n > highest)
                {
                    errors.Add((pointer, SpecErrorCodes.InvalidValue, $"{at} is {n.ToString(CultureInfo.InvariantCulture)}; the most it can be is {highest.ToString(CultureInfo.InvariantCulture)}.", null));
                }

                break;
        }
    }

    private static decimal? Number(JsonValue value) =>
        value.GetValueKind() == JsonValueKind.Number ? AsDecimal(value) : null;

    /// <summary>A JSON number as a decimal, whatever .NET type holds it (a long read from YAML, a JsonElement read from a file).</summary>
    public static decimal AsDecimal(JsonValue value) =>
        decimal.Parse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture);

    private static bool Is(JsonNode? value, string type) => type switch
    {
        "object" => value is JsonObject,
        "array" => value is JsonArray,
        "string" => value is JsonValue v && v.GetValueKind() == JsonValueKind.String,
        "boolean" => value is JsonValue b && b.GetValueKind() is JsonValueKind.True or JsonValueKind.False,
        "integer" => value is JsonValue i && i.GetValueKind() == JsonValueKind.Number && AsDecimal(i) % 1 == 0,
        "number" => value is JsonValue n && n.GetValueKind() == JsonValueKind.Number,
        "null" => value is null,
        _ => true,
    };

    private static string TypeOf(JsonNode? value) => value switch
    {
        null => "null",
        JsonObject => "object",
        JsonArray => "array",
        JsonValue v => v.GetValueKind() switch
        {
            JsonValueKind.String => "string",
            JsonValueKind.Number => "number",
            JsonValueKind.True or JsonValueKind.False => "boolean",
            _ => "value",
        },
        _ => "value",
    };

    private static string Article(string type) => type switch
    {
        "object" => "a mapping (key: value pairs)",
        "array" => "a list",
        "string" => "text",
        "integer" => "a whole number",
        "number" => "a number",
        "boolean" => "true or false",
        "null" => "empty",
        _ => type,
    };

    private static string Show(JsonNode? value) =>
        value is JsonValue v && v.TryGetValue<string>(out var text) ? $"'{text}'" : value?.ToJsonString() ?? "empty";

    private static string Describe(string pointer) =>
        string.Join('.', pointer.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Replace("~1", "/").Replace("~0", "~")));
}
