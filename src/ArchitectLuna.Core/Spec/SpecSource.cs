using YamlDotNet.RepresentationModel;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// Where each feature, entity, field, command, query and param of a loaded spec was written, so checks
/// that run after loading can still name a line. Elements are found by reference, not by value: two
/// equal fields are two places.
/// </summary>
public sealed class SpecSource
{
    private readonly Dictionary<object, (string Path, YamlNode Node)> _places = new(ReferenceEqualityComparer.Instance);

    internal void Add(object element, string path, YamlNode node) => _places[element] = (path, node);

    /// <summary>Every pack key read so far, from the spec and the files it includes (docs/plans/024-pattern-packs.md).</summary>
    public List<SpecExtensionUse> ExtensionUses { get; } = new();

    /// <summary>
    /// A diagnostic at <paramref name="element"/>, or at a value inside it: <c>"type"</c>, or
    /// <c>"rules", 0</c>. A step that isn't written in the spec is skipped, so the nearest place that is counts.
    /// </summary>
    public SpecDiagnostic Diagnostic(string code, string message, object? element, string? suggestion = null, params object[] steps)
    {
        if (element is null || !_places.TryGetValue(element, out var place))
        {
            return new SpecDiagnostic(code, message, Suggestion: suggestion);
        }

        var (path, node) = place;
        foreach (var step in steps)
        {
            switch (step, node)
            {
                case (string key, YamlMappingNode map) when map.Children.TryGetValue(new YamlScalarNode(key), out var value):
                    (path, node) = ($"{path}.{key}", value);
                    break;
                case ("type", YamlMappingNode { Children.Count: 1 } shorthand): // - CustomerId: Guid
                    node = shorthand.Children[0].Value;
                    break;
                case (int index, YamlSequenceNode list) when index < list.Children.Count:
                    (path, node) = ($"{path}[{index}]", list.Children[index]);
                    break;
            }
        }

        return new SpecDiagnostic(code, message, path, (int)node.Start.Line, (int)node.Start.Column, suggestion);
    }
}
