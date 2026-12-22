using System.Text.RegularExpressions;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// Using aliases for entities whose name is also a namespace where a handler lives: an Equipment
/// entity in an Equipment feature, or in any feature or module a handler can see. C# finds a
/// surrounding namespace before anything imported at the top of the file, so the bare name would mean
/// the namespace (CS0118). An alias placed after the handler's own namespace line wins, which lets
/// generated and hand-written code alike keep saying <c>Equipment</c>. Names that don't clash get
/// no alias, so their files stay as they are.
/// </summary>
public static class EntityAliases
{
    /// <param name="body">
    /// The handler's statements. A CRUD handler only gets aliases for entities it mentions; a bespoke
    /// one (<see cref="HandlerBinding.Stub"/>) gets every clashing entity, for the code to be written.
    /// </param>
    public static IReadOnlyList<string> For(GenerationContext context, FeatureModel feature, string entityNamespace, string body)
    {
        var entities = context.Entities.Count > 0 ? context.Entities.Select(e => e.Entity) : feature.Entities;
        var visible = VisibleNamespaces(context, feature);
        return entities
            .Select(e => e.Name)
            .Distinct(StringComparer.Ordinal)
            .Where(name => visible.Contains(name) && (body == HandlerBinding.Stub || Regex.IsMatch(body, $@"\b{name}\b")))
            .Order(StringComparer.Ordinal)
            .Select(name => $"{name} = global::{entityNamespace}.{name}")
            .ToList();
    }

    /// <summary>The namespaces a handler of <paramref name="feature"/> can name without a prefix: the children of each one around it.</summary>
    private static HashSet<string> VisibleNamespaces(GenerationContext context, FeatureModel feature)
    {
        var own = context.Application.ForFeature(feature).RootNamespace + ".";
        var features = context.Features.Count > 0 ? context.Features : new[] { feature };
        var visible = new HashSet<string>(StringComparer.Ordinal);
        foreach (var other in features)
        {
            foreach (var operation in other.Commands.Select(c => c.Name).Concat(other.Queries.Select(q => q.Name)))
            {
                var parent = string.Empty;
                foreach (var segment in $"{context.Application.ForFeature(other).RootNamespace}.{operation}".Split('.'))
                {
                    if (own.StartsWith(parent, StringComparison.Ordinal))
                    {
                        visible.Add(segment);
                    }

                    parent += segment + ".";
                }
            }
        }

        return visible;
    }
}
