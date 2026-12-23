using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// What re-applying a spec changes in an existing model, in readable terms
/// (<c>entity Invoices.LineItem</c>, <c>field Invoices.Invoice.DueDate</c>). Used by <c>apply</c>
/// to report what it did and to refuse removals unless the user allows them.
/// </summary>
public sealed record SpecDiff(IReadOnlyList<string> Added, IReadOnlyList<string> Removed, IReadOnlyList<string> Changed)
{
    /// <summary>
    /// Entities and fields renamed with <c>renamedFrom</c>: <c>entity Customers.Customer -> Client</c>,
    /// <c>field Customers.Customer.Phone -> MobileNumber</c>. Not removals.
    /// </summary>
    public IReadOnlyList<string> Renamed { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Problems with a <c>renamedFrom</c>, in the model-error form (<c>entity 'Customers.Customer': field 'MobileNumber' ...</c>).
    /// </summary>
    public IReadOnlyList<string> RenameErrors { get; init; } = Array.Empty<string>();

    public bool IsEmpty => Added.Count == 0 && Removed.Count == 0 && Changed.Count == 0 && Renamed.Count == 0;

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
        var renamed = new List<string>();
        var renameErrors = new List<string>();

        if (current.Database.ApplyMode != desired.Database.ApplyMode)
        {
            changed.Add($"database.applyMode {DatabaseApplyModeParser.ToKebabCase(current.Database.ApplyMode)} -> {DatabaseApplyModeParser.ToKebabCase(desired.Database.ApplyMode)}");
        }

        if (current.ApiVersion != desired.ApiVersion)
        {
            static string Text(int version) => version == 0 ? "none" : $"{version}";
            changed.Add($"apiVersion {Text(current.ApiVersion)} -> {Text(desired.ApiVersion)} (every route changes)");
        }

        // Entities renamed with renamedFrom, old name -> new name, across the whole model: links (references)
        // and results (returns) that follow a renamed entity are not a change of their own.
        var entityRenames = EntityRenames(current, desired);

        // Keyed on module + name: moving a feature to another module moves all of its files, so it is
        // reported (and guarded) as a removal plus an addition.
        Match(current.Features, desired.Features, f => f.Module is null ? f.Name : $"{f.Module}/{f.Name}", "feature", added, removed, (oldFeature, newFeature) =>
        {
            var prefix = newFeature.Name;

            // A renamed entity is matched with the old one under its new name: no removal, no addition.
            var oldEntities = oldFeature.Entities.Select(e => Follow(e, entityRenames)).ToList();
            foreach (var entity in newFeature.Entities.Where(e => e.RenamedFrom is not null && oldFeature.Entities.All(o => o.Name != e.Name)))
            {
                var old = oldFeature.Entities.FirstOrDefault(o => o.Name == entity.RenamedFrom);
                if (old is not null && entityRenames.GetValueOrDefault(old.Name) == entity.Name)
                {
                    renamed.Add($"entity {prefix}.{old.Name} -> {entity.Name}");
                    oldEntities[oldFeature.Entities.IndexOf(old)] = Follow(old, entityRenames, entity.Name);
                }
                else if (old is not null)
                {
                    renameErrors.Add($"entity '{prefix}.{entity.Name}' is renamedFrom '{entity.RenamedFrom}', but '{entity.Name}' is already an entity of this solution.");
                }
                else if (!desired.Features.SelectMany(f => f.Entities).Any(e => e.Name == entity.RenamedFrom))
                {
                    var elsewhere = current.Features.FirstOrDefault(f => f != oldFeature && f.Entities.Any(e => e.Name == entity.RenamedFrom));
                    renameErrors.Add(elsewhere is not null
                        ? $"entity '{prefix}.{entity.Name}' is renamedFrom '{entity.RenamedFrom}', which is in feature '{elsewhere.Name}'. Rename it there first, then move it in another apply (a move is a removal plus an addition)."
                        : $"entity '{prefix}.{entity.Name}' is renamedFrom '{entity.RenamedFrom}', which isn't an entity of feature {prefix}. Entities: {(oldFeature.Entities.Count == 0 ? "none" : string.Join(", ", oldFeature.Entities.Select(o => o.Name)))}.");
                }
            }

            Match(oldEntities, newFeature.Entities, e => e.Name, $"entity {prefix}.", added, removed, (oldEntity, newEntity) =>
            {
                if (Describe(oldEntity) != Describe(newEntity))
                {
                    changed.Add($"entity {prefix}.{newEntity.Name} behaviours: {Describe(oldEntity)} -> {Describe(newEntity)}");
                }

                if (DescribeOverlap(oldEntity) != DescribeOverlap(newEntity))
                {
                    changed.Add($"entity {prefix}.{newEntity.Name} noOverlap: {DescribeOverlap(oldEntity)} -> {DescribeOverlap(newEntity)}");
                }

                // A rename (renamedFrom) is matched with the old field under its new name: no removal, no addition.
                var oldFields = oldEntity.Fields.ToList();
                foreach (var field in newEntity.Fields.Where(f => f.RenamedFrom is not null && oldEntity.Fields.All(o => o.Name != f.Name)))
                {
                    var where = $"entity '{prefix}.{newEntity.Name}': field '{field.Name}'";
                    var old = oldFields.FirstOrDefault(o => o.Name == field.RenamedFrom);
                    if (newEntity.Fields.Any(f => f.Name == field.RenamedFrom))
                    {
                        renameErrors.Add($"{where} is renamedFrom '{field.RenamedFrom}', which is still a field. Remove '{field.RenamedFrom}' to rename it.");
                    }
                    else if (old is null)
                    {
                        renameErrors.Add($"{where} is renamedFrom '{field.RenamedFrom}', which isn't a field of {newEntity.Name}. Fields: {string.Join(", ", oldEntity.Fields.Select(o => o.Name))}.");
                    }
                    else if (old.Type != field.Type || old.Default != field.Default)
                    {
                        renameErrors.Add($"{where} is renamedFrom '{field.RenamedFrom}' but changes its type or default ({Describe(old)} -> {Describe(field)}). Rename it first with the same type and default, then change it in another apply.");
                    }
                    else
                    {
                        renamed.Add($"field {prefix}.{newEntity.Name}.{old.Name} -> {field.Name}");
                        oldFields[oldFields.IndexOf(old)] = new FieldModel
                        {
                            Name = field.Name, Type = old.Type, Values = old.Values, Default = old.Default, Rules = old.Rules,
                            ReadOnly = old.ReadOnly, References = old.References, Unique = old.Unique, Index = old.Index,
                        };
                    }
                }

                Match(oldFields, newEntity.Fields, f => f.Name, $"field {prefix}.{newEntity.Name}.", added, removed, (oldField, newField) =>
                {
                    if (Describe(oldField) != Describe(newField))
                    {
                        changed.Add($"field {prefix}.{newEntity.Name}.{newField.Name}: {Describe(oldField)} -> {Describe(newField)}");
                    }
                });
            });

            Match(Bespoke(oldFeature.Commands), Bespoke(newFeature.Commands), c => c.Name, $"command {prefix}.", added, removed, (oldCommand, newCommand) =>
            {
                if (Describe(oldCommand, entityRenames) != Describe(newCommand))
                {
                    changed.Add($"command {prefix}.{newCommand.Name}");
                }
            });

            Match(Bespoke(oldFeature.Queries), Bespoke(newFeature.Queries), q => q.Name, $"query {prefix}.", added, removed, (oldQuery, newQuery) =>
            {
                if (Describe(oldQuery, entityRenames) != Describe(newQuery))
                {
                    changed.Add($"query {prefix}.{newQuery.Name}");
                }
            });
        });

        changed.AddRange(PackKeyChanges(current, desired));
        return new SpecDiff(added, removed, changed) { Renamed = renamed, RenameErrors = renameErrors };
    }

    /// <summary>Pack keys (docs/plans/024-pattern-packs.md) added, removed or changed on elements both models have.</summary>
    private static IEnumerable<string> PackKeyChanges(ArchitectModel current, ArchitectModel desired)
    {
        IEnumerable<string> Compare(string where, Dictionary<string, string>? before, Dictionary<string, string>? after)
        {
            before ??= new Dictionary<string, string>();
            after ??= new Dictionary<string, string>();
            foreach (var key in before.Keys.Union(after.Keys).Order(StringComparer.Ordinal))
            {
                var had = before.TryGetValue(key, out var old);
                var has = after.TryGetValue(key, out var now);
                if (had != has || old != now)
                {
                    yield return $"{key} on {where} {(!had ? "added" : !has ? "removed" : "changed")}";
                }
            }
        }

        var lines = Compare("the solution", current.Extensions, desired.Extensions).ToList();
        foreach (var feature in desired.Features)
        {
            var old = current.Features.FirstOrDefault(f => f.Name == feature.Name && f.Module == feature.Module);
            if (old is null)
            {
                continue;
            }

            lines.AddRange(Compare($"feature {feature.Name}", old.Extensions, feature.Extensions));
            foreach (var entity in feature.Entities)
            {
                if (old.Entities.FirstOrDefault(e => e.Name == entity.Name) is { } oldEntity)
                {
                    lines.AddRange(Compare($"entity {feature.Name}.{entity.Name}", oldEntity.Extensions, entity.Extensions));
                }
            }

            foreach (var command in Bespoke(feature.Commands))
            {
                if (Bespoke(old.Commands).FirstOrDefault(c => c.Name == command.Name) is { } oldCommand)
                {
                    lines.AddRange(Compare($"command {feature.Name}.{command.Name}", oldCommand.Extensions, command.Extensions));
                }
            }

            foreach (var query in Bespoke(feature.Queries))
            {
                if (Bespoke(old.Queries).FirstOrDefault(q => q.Name == query.Name) is { } oldQuery)
                {
                    lines.AddRange(Compare($"query {feature.Name}.{query.Name}", oldQuery.Extensions, query.Extensions));
                }
            }
        }

        return lines;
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

    /// <summary>
    /// Old name -> new name for each entity of <paramref name="desired"/> whose <c>renamedFrom</c> is an entity
    /// of <paramref name="current"/> in the same feature, when no entity of <paramref name="desired"/> has the old
    /// name any more and the new name is new.
    /// </summary>
    public static IReadOnlyDictionary<string, string> EntityRenames(ArchitectModel current, ArchitectModel desired)
    {
        var renames = new Dictionary<string, string>(StringComparer.Ordinal);
        var currentNames = current.Features.SelectMany(f => f.Entities).Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        var desiredNames = desired.Features.SelectMany(f => f.Entities).Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var feature in desired.Features)
        {
            var oldFeature = current.Features.FirstOrDefault(f => f.Name == feature.Name && f.Module == feature.Module);
            foreach (var entity in feature.Entities.Where(e => e.RenamedFrom is not null))
            {
                if (oldFeature is not null
                    && oldFeature.Entities.Any(e => e.Name == entity.RenamedFrom)
                    && !currentNames.Contains(entity.Name)
                    && !desiredNames.Contains(entity.RenamedFrom!))
                {
                    renames[entity.RenamedFrom!] = entity.Name;
                }
            }
        }

        return renames;
    }

    /// <summary>The old entity as it reads after the renames: its links and, with <paramref name="name"/>, its own name.</summary>
    private static EntityModel Follow(EntityModel entity, IReadOnlyDictionary<string, string> renames, string? name = null) =>
        renames.Count == 0 && name is null
            ? entity
            : new EntityModel
            {
                Name = name ?? entity.Name,
                Behaviours = entity.Behaviours,
                NoOverlap = entity.NoOverlap,
                Extensions = entity.Extensions,
                Fields = entity.Fields.Select(f => f.References is { } target && renames.TryGetValue(target, out var to)
                    ? new FieldModel
                    {
                        Name = f.Name, Type = f.Type, Values = f.Values, Default = f.Default, Rules = f.Rules, ReadOnly = f.ReadOnly,
                        References = to, Unique = f.Unique, Index = f.Index, RenamedFrom = f.RenamedFrom,
                    }
                    : f).ToList(),
            };

    private static IEnumerable<CommandModel> Bespoke(IEnumerable<CommandModel> commands) => commands.Where(c => c.EntityName is null);

    private static IEnumerable<QueryModel> Bespoke(IEnumerable<QueryModel> queries) => queries.Where(q => q.EntityName is null);

    private static string DescribeOverlap(EntityModel entity) =>
        entity.NoOverlap is { } o ? SpecWriter.NoOverlapText(new NoOverlapSpec(o.From, o.To, o.Per, o.EndTaken)) : "none";

    private static string Describe(EntityModel entity) =>
        $"[{string.Join(", ", EntityBehaviours.Of(entity).Select(b => b.Name))}]";

    private static string Describe(FieldModel field) =>
        field.Type
        + (field.Values is null ? string.Empty : $" ({string.Join(", ", field.Values)})")
        + (field.Default is null ? string.Empty : $" default '{field.Default}'")
        + (field.ReadOnly ? " readOnly" : string.Empty)
        + (field.Unique ? " unique" : string.Empty)
        + (field.Index ? " index" : string.Empty)
        + (field.References is null ? string.Empty : $" references {field.References}")
        + (field.Rules.Count == 0 ? string.Empty : $" [{string.Join(", ", field.Rules)}]");

    private static string Describe(CommandModel command, IReadOnlyDictionary<string, string>? renames = null) =>
        $"{command.Kind}|{command.Route}|{string.Join(";", command.Fields.Select(f => $"{f.Name}:{Describe(f)}"))}|{Returns(command.Returns, renames) ?? Describe(command.ResultFields)}|{command.IsCollection}";

    private static string Describe(QueryModel query, IReadOnlyDictionary<string, string>? renames = null) =>
        $"{query.Route}|{Describe(query.Params)}|{Returns(query.Returns, renames) ?? Describe(query.ResultFields)}|{query.IsCollection}|{query.IsPaged}";

    private static string? Returns(string? returns, IReadOnlyDictionary<string, string>? renames) =>
        returns is not null && renames is not null && renames.TryGetValue(returns, out var to) ? to : returns;

    private static string Describe(IEnumerable<ParamModel> fields) => string.Join(";", fields.Select(p => $"{p.Name}:{p.Type}[{string.Join(", ", p.Rules)}]"));
}
