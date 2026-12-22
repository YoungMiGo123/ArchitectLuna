using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// What re-applying a spec changes in an existing model, in readable terms
/// (<c>entity Invoices.LineItem</c>, <c>field Invoices.Invoice.DueDate</c>). Used by <c>apply</c>
/// to report what it did and to refuse removals unless the user allows them.
/// </summary>
public sealed record SpecDiff(IReadOnlyList<string> Added, IReadOnlyList<string> Removed, IReadOnlyList<string> Changed)
{
    public bool IsEmpty => Added.Count == 0 && Removed.Count == 0 && Changed.Count == 0;

    /// <summary>
    /// Compares the features of <paramref name="current"/> (the solution's model) with
    /// <paramref name="desired"/> (built from the spec). Entities and their fields, and bespoke
    /// (non-CRUD) commands and queries, are compared by name; a changed field type, rule list,
    /// command kind/fields/result/route or query params/route counts as a change. CRUD operations aren't
    /// listed separately because they follow their entity. Scaffold settings are not compared
    /// here (see <c>SpecApplier</c>), except the database apply mode and the API version.
    /// </summary>
    public static SpecDiff Compare(ArchitectModel current, ArchitectModel desired)
    {
        var added = new List<string>();
        var removed = new List<string>();
        var changed = new List<string>();

        if (current.Database.ApplyMode != desired.Database.ApplyMode)
        {
            changed.Add($"database.applyMode {DatabaseApplyModeParser.ToKebabCase(current.Database.ApplyMode)} -> {DatabaseApplyModeParser.ToKebabCase(desired.Database.ApplyMode)}");
        }

        if (current.ApiVersion != desired.ApiVersion)
        {
            static string Text(int version) => version == 0 ? "none" : $"{version}";
            changed.Add($"apiVersion {Text(current.ApiVersion)} -> {Text(desired.ApiVersion)} (every route changes)");
        }

        // Keyed on module + name: moving a feature to another module moves all of its files, so it is
        // reported (and guarded) as a removal plus an addition.
        Match(current.Features, desired.Features, f => f.Module is null ? f.Name : $"{f.Module}/{f.Name}", "feature", added, removed, (oldFeature, newFeature) =>
        {
            var prefix = newFeature.Name;
            Match(oldFeature.Entities, newFeature.Entities, e => e.Name, $"entity {prefix}.", added, removed, (oldEntity, newEntity) =>
            {
                if (Describe(oldEntity) != Describe(newEntity))
                {
                    changed.Add($"entity {prefix}.{newEntity.Name} behaviours: {Describe(oldEntity)} -> {Describe(newEntity)}");
                }

                Match(oldEntity.Fields, newEntity.Fields, f => f.Name, $"field {prefix}.{newEntity.Name}.", added, removed, (oldField, newField) =>
                {
                    if (Describe(oldField) != Describe(newField))
                    {
                        changed.Add($"field {prefix}.{newEntity.Name}.{newField.Name}: {Describe(oldField)} -> {Describe(newField)}");
                    }
                });
            });

            Match(Bespoke(oldFeature.Commands), Bespoke(newFeature.Commands), c => c.Name, $"command {prefix}.", added, removed, (oldCommand, newCommand) =>
            {
                if (Describe(oldCommand) != Describe(newCommand))
                {
                    changed.Add($"command {prefix}.{newCommand.Name}");
                }
            });

            Match(Bespoke(oldFeature.Queries), Bespoke(newFeature.Queries), q => q.Name, $"query {prefix}.", added, removed, (oldQuery, newQuery) =>
            {
                if (Describe(oldQuery) != Describe(newQuery))
                {
                    changed.Add($"query {prefix}.{newQuery.Name}");
                }
            });
        });

        return new SpecDiff(added, removed, changed);
    }

    private static void Match<T>(
        IEnumerable<T> oldItems,
        IEnumerable<T> newItems,
        Func<T, string> key,
        string label,
        List<string> added,
        List<string> removed,
        Action<T, T> both)
    {
        var oldByKey = oldItems.GroupBy(key).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var newList = newItems.ToList();
        var separator = label.EndsWith('.') ? string.Empty : " ";

        foreach (var item in newList)
        {
            if (oldByKey.TryGetValue(key(item), out var old))
            {
                both(old, item);
            }
            else
            {
                added.Add($"{label}{separator}{key(item)}");
            }
        }

        var newKeys = newList.Select(key).ToHashSet(StringComparer.Ordinal);
        removed.AddRange(oldByKey.Keys.Where(k => !newKeys.Contains(k)).Select(k => $"{label}{separator}{k}"));
    }

    private static IEnumerable<CommandModel> Bespoke(IEnumerable<CommandModel> commands) => commands.Where(c => c.EntityName is null);

    private static IEnumerable<QueryModel> Bespoke(IEnumerable<QueryModel> queries) => queries.Where(q => q.EntityName is null);

    private static string Describe(EntityModel entity) =>
        $"[{string.Join(", ", EntityBehaviours.Of(entity).Select(b => b.Name))}]";

    private static string Describe(FieldModel field) =>
        field.Type
        + (field.Values is null ? string.Empty : $" ({string.Join(", ", field.Values)})")
        + (field.Default is null ? string.Empty : $" default '{field.Default}'")
        + (field.ReadOnly ? " readOnly" : string.Empty)
        + (field.Unique ? " unique" : string.Empty)
        + (field.References is null ? string.Empty : $" references {field.References}")
        + (field.Rules.Count == 0 ? string.Empty : $" [{string.Join(", ", field.Rules)}]");

    private static string Describe(CommandModel command) =>
        $"{command.Kind}|{command.Route}|{string.Join(";", command.Fields.Select(f => $"{f.Name}:{Describe(f)}"))}|{command.Returns ?? Describe(command.ResultFields)}|{command.IsCollection}";

    private static string Describe(QueryModel query) =>
        $"{query.Route}|{Describe(query.Params)}|{query.Returns ?? Describe(query.ResultFields)}|{query.IsCollection}|{query.IsPaged}";

    private static string Describe(IEnumerable<ParamModel> fields) => string.Join(";", fields.Select(p => $"{p.Name}:{p.Type}[{string.Join(", ", p.Rules)}]"));
}
