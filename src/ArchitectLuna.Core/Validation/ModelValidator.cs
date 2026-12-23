using System.Text.RegularExpressions;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Core.Validation;

public static partial class ModelValidator
{
    private static readonly string[] KnownAdapters = { "mediator", "wolverine" };

    /// <param name="isWholeSolution">
    /// False when <paramref name="model"/> is one feature on its own, whose links to entities in other
    /// features can't be checked.
    /// </param>
    public static ValidationResult Validate(ArchitectModel model, bool isWholeSolution = true)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(model.SolutionName))
        {
            errors.Add("solutionName is required.");
        }

        if (string.IsNullOrWhiteSpace(model.Namespace))
        {
            errors.Add("namespace is required.");
        }

        if (!KnownAdapters.Contains(model.Adapter))
        {
            errors.Add($"adapter must be one of [{string.Join(", ", KnownAdapters)}], was '{model.Adapter}'.");
        }

        if (model.Layout is null)
        {
            errors.Add($"layout is required and must be one of [{string.Join(", ", Enum.GetNames<SolutionLayout>())}].");
        }

        var featureNames = new HashSet<string>(StringComparer.Ordinal);
        // One DbContext / document store per solution, so an entity name must be unique across
        // every feature and module (it is a DbSet name and a table/document name).
        var entityOwners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var feature in model.Features)
        {
            if (!featureNames.Add(feature.Name))
            {
                errors.Add($"duplicate feature name '{feature.Name}'.");
            }

            if (feature.Module is not null && !Identifier().IsMatch(feature.Module))
            {
                errors.Add($"feature '{feature.Name}': module '{feature.Module}' is not a valid C# name (letters, digits and '_', not starting with a digit).");
            }

            foreach (var entity in feature.Entities)
            {
                if (entityOwners.TryGetValue(entity.Name, out var owner) && owner != feature.Name)
                {
                    errors.Add($"entity '{entity.Name}' exists in both feature '{owner}' and feature '{feature.Name}'; entity names must be unique across the solution.");
                }

                entityOwners.TryAdd(entity.Name, feature.Name);

                foreach (var unknown in (entity.Behaviours ?? EntityBehaviours.Default).Except(EntityBehaviours.Names))
                {
                    errors.Add($"entity '{feature.Name}.{entity.Name}': '{unknown}' is not a behaviour; allowed: {string.Join(", ", EntityBehaviours.Names)}.");
                }

                if (entity.Fields.Any(f => f.Name == "Id"))
                {
                    errors.Add($"entity '{feature.Name}.{entity.Name}': remove field 'Id'; every entity already has one.");
                }

                foreach (var field in entity.Fields.Where(f => f.ReadOnly && f.Rules.Count > 0))
                {
                    errors.Add($"entity '{feature.Name}.{entity.Name}': field '{field.Name}' is readOnly, so its rules are never checked; remove them.");
                }

                foreach (var field in entity.Fields.Where(f => f.Unique && (f.Type.Contains('[') || f.Type.Contains('<'))))
                {
                    errors.Add($"entity '{feature.Name}.{entity.Name}': field '{field.Name}' can't be unique, because '{field.Type}' holds several values.");
                }

                ValidateNoOverlap(feature, entity, errors);

                foreach (var behaviour in EntityBehaviours.Of(entity))
                {
                    foreach (var field in entity.Fields.Where(f => behaviour.Properties.Any(p => p.Name == f.Name)))
                    {
                        errors.Add($"entity '{feature.Name}.{entity.Name}': field '{field.Name}' already comes from the '{behaviour.Name}' behaviour; remove the field, or list the entity's behaviours without '{behaviour.Name}'.");
                    }
                }
            }

            ValidateCommands(feature, errors);
            ValidateQueries(feature, errors);
        }

        ValidateReferences(model, isWholeSolution, errors);
        ValidateEnums(model, errors);
        ValidateResults(model, isWholeSolution, errors);
        errors.AddRange(RouteInference.FindCollisions(model));

        return new ValidationResult(errors);
    }

    private static void ValidateCommands(FeatureModel feature, List<string> errors)
    {
        var commandNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var command in feature.Commands)
        {
            if (!commandNames.Add(command.Name))
            {
                errors.Add($"duplicate command '{command.Name}' in feature '{feature.Name}'.");
            }

            var fieldNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in command.Fields)
            {
                if (!fieldNames.Add(field.Name))
                {
                    errors.Add($"duplicate field '{field.Name}' on command '{feature.Name}.{command.Name}'.");
                }
            }
        }
    }

    private static void ValidateEnums(ArchitectModel model, List<string> errors)
    {
        var enumValues = EnumTypes.DeclaredIn(model).GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.First().Values.ToList());
        foreach (var feature in model.Features)
        {
            foreach (var (owner, fields) in feature.Entities.Select(e => ($"entity '{feature.Name}.{e.Name}'", e.Fields))
                .Concat(feature.Commands.Where(c => c.EntityName is null).Select(c => ($"command '{feature.Name}.{c.Name}'", c.Fields))))
            {
                foreach (var field in fields)
                {
                    ValidateEnumValues($"{owner}: field '{field.Name}'", field, errors);
                    ValidateDefault($"{owner}: field '{field.Name}'", field, field.Values ?? enumValues.GetValueOrDefault(field.Type.Trim().TrimEnd('?')), errors);
                }
            }

            var outputs = feature.Queries.Where(q => q.EntityName is null).Select(q => ($"query '{feature.Name}.{q.Name}'", q.Params.Concat(q.Returns is null ? q.ResultFields : new List<ParamModel>())))
                .Concat(feature.Commands.Where(c => c.EntityName is null && c.Returns is null).Select(c => ($"command '{feature.Name}.{c.Name}'", c.ResultFields.AsEnumerable())));
            foreach (var (owner, fields) in outputs)
            {
                foreach (var field in fields.Where(p => EnumTypes.IsEnum(p.Type)))
                {
                    errors.Add($"{owner}: '{field.Name}' can't declare an enum; use the name of an enum that an entity's or command's field declares, such as MachineStatus for the Status of Machine.");
                }
            }
        }

        var entities = model.Features.SelectMany(f => f.Entities).Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var enums in EnumTypes.DeclaredIn(model).GroupBy(e => e.Name, StringComparer.Ordinal))
        {
            var fields = string.Join(" and ", enums.Select(e => $"{e.Owner}.{e.Field}").Distinct());
            if (enums.Select(e => (e.Owner, e.Field)).Distinct().Count() > 1)
            {
                errors.Add($"two enums would be called '{enums.Key}', from {fields}; rename one of the fields.");
            }

            if (entities.Contains(enums.Key))
            {
                errors.Add($"enum '{enums.Key}' has the same name as an entity (an enum is named after its owner and field, here {fields}); rename the field or the entity.");
            }
        }
    }

    private static void ValidateDefault(string field, FieldModel model, List<string>? enumValues, List<string> errors)
    {
        if (model.Default is null)
        {
            return;
        }

        if (model.Unique)
        {
            errors.Add($"{field} is unique, so it can't have a default: a second row would always be a duplicate.");
        }

        var type = model.Type.Trim().TrimEnd('?');
        if (enumValues is null && !FieldDefaults.Types.Contains(type))
        {
            errors.Add($"{field} has type '{model.Type}', which can't have a default; only {string.Join(", ", FieldDefaults.Types)} and enums can.");
        }
        else if (FieldDefaults.Literal(new FieldModel { Name = model.Name, Type = model.Type, Values = enumValues, Default = model.Default }) is null)
        {
            var expected = enumValues is null ? $"{(type == "int" ? "an" : "a")} {type}" : $"one of {string.Join(", ", enumValues)}";
            errors.Add($"{field}: the default '{model.Default}' isn't {expected}.");
        }
    }

    private static void ValidateEnumValues(string field, FieldModel model, List<string> errors)
    {
        if (!EnumTypes.IsEnum(model.Type))
        {
            if (model.Values is not null)
            {
                errors.Add($"{field} has values, but its type is '{model.Type}'; make it 'type: enum'.");
            }

            return;
        }

        if (model.Values is not { Count: > 0 })
        {
            errors.Add($"{field} has type enum, so list its values, such as 'values: [Available, Rented]'.");
            return;
        }

        foreach (var value in model.Values.Where(v => !Identifier().IsMatch(v) || CSharpKeywords.Contains(v)))
        {
            errors.Add($"{field}: '{value}' can't be a value; use a C# name (letters, digits and '_', not starting with a digit, not a C# keyword).");
        }

        // Case is ignored when a value is read.
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in model.Values.Where(v => !seen.Add(v)))
        {
            errors.Add($"{field}: '{value}' is listed twice (upper and lower case count as the same).");
        }
    }

    private static readonly HashSet<string> CSharpKeywords = new((
        "abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit " +
        "extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out " +
        "override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true " +
        "try typeof uint ulong unchecked unsafe ushort using virtual void volatile while").Split(' '), StringComparer.Ordinal);

    /// <summary>
    /// ", which was renamed to 'Client'" when <paramref name="name"/> is an entity's <c>renamedFrom</c>, so the
    /// message says what to write instead (docs/plans/017, gap 13).
    /// </summary>
    private static string RenamedTo(ArchitectModel model, string name) =>
        model.Features.SelectMany(f => f.Entities).FirstOrDefault(e => e.RenamedFrom == name) is { } renamed
            ? $" It was renamed to '{renamed.Name}': write '{renamed.Name}'."
            : string.Empty;

    /// <summary>The types a <c>noOverlap</c> period can be of (docs/plans/019).</summary>
    public static readonly IReadOnlyList<string> PeriodTypes = new[] { "DateOnly", "DateTime", "DateTimeOffset" };

    private static void ValidateNoOverlap(FeatureModel feature, EntityModel entity, List<string> errors)
    {
        if (entity.NoOverlap is not { } overlap)
        {
            return;
        }

        var owner = $"entity '{feature.Name}.{entity.Name}'";
        FieldModel? Find(string key, string name)
        {
            var field = entity.Fields.FirstOrDefault(f => f.Name == name);
            if (field is null)
            {
                errors.Add($"{owner}: noOverlap.{key} '{name}' is not one of {entity.Name}'s fields ({string.Join(", ", entity.Fields.Select(f => f.Name))}).");
            }
            else if (field.ReadOnly)
            {
                errors.Add($"{owner}: noOverlap.{key} '{name}' is readOnly, so Create and Update can't check it; remove readOnly or pick another field.");
            }

            return field;
        }

        var from = Find("from", overlap.From);
        var to = Find("to", overlap.To);
        var per = overlap.Per is null ? null : Find("per", overlap.Per);
        if (from is not null && from.Type.EndsWith('?'))
        {
            errors.Add($"{owner}: noOverlap.from '{from.Name}' must be required ({from.Type.TrimEnd('?')}, not {from.Type}): a period needs a start.");
        }

        if (from is not null && !PeriodTypes.Contains(from.Type.TrimEnd('?')))
        {
            errors.Add($"{owner}: noOverlap.from '{from.Name}' is {from.Type}; a period is a {string.Join(", ", PeriodTypes.SkipLast(1))} or {PeriodTypes[^1]}.");
        }
        else if (from is not null && to is not null && from.Type.TrimEnd('?') != to.Type.TrimEnd('?'))
        {
            errors.Add($"{owner}: noOverlap.to '{to.Name}' is {to.Type}, but from '{from.Name}' is {from.Type}; give both the same type.");
        }

        if (from is not null && to is not null && from.Name == to.Name)
        {
            errors.Add($"{owner}: noOverlap.to is '{to.Name}', the same as from; the period needs a start and an end.");
        }

        if (per is not null && (per.Type.EndsWith('?') || per.Type.Contains('[') || per.Type.Contains('<')))
        {
            errors.Add($"{owner}: noOverlap.per '{per.Name}' is {per.Type}; it must be a required single value, such as Guid.");
        }
    }

    private static void ValidateReferences(ArchitectModel model, bool isWholeSolution, List<string> errors)
    {
        var entities = model.Features.SelectMany(f => f.Entities).Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var feature in model.Features)
        {
            foreach (var entity in feature.Entities)
            {
                if (entity.RenamedFrom is { } from && (from == entity.Name || entities.Contains(from)))
                {
                    errors.Add(from == entity.Name
                        ? $"entity '{feature.Name}.{entity.Name}' is renamedFrom '{from}', its own name. Leave renamedFrom out, or give the entity its new name."
                        : $"entity '{feature.Name}.{entity.Name}' is renamedFrom '{from}', which is still an entity. Remove '{from}' to rename it, or, if the rename has already been applied, remove renamedFrom.");
                }

                foreach (var field in entity.Fields.Where(f => f.References is not null))
                {
                    if (isWholeSolution && !entities.Contains(field.References!))
                    {
                        errors.Add($"entity '{feature.Name}.{entity.Name}': field '{field.Name}' references '{field.References}', but '{field.References}' is not an entity in this spec.{RenamedTo(model, field.References!)}");
                    }

                    if (field.Type.Trim() is not ("Guid" or "Guid?"))
                    {
                        errors.Add($"entity '{feature.Name}.{entity.Name}': field '{field.Name}' references an entity, so its type must be Guid or Guid?, not '{field.Type}'.");
                    }

                    // A link is also a filter on the entity's list, next to Page and PageSize (docs/plans/020).
                    if (field.Name is "Page" or "PageSize")
                    {
                        errors.Add($"entity '{feature.Name}.{entity.Name}': field '{field.Name}' references an entity, so it filters the list; rename it, because the list already has a '{field.Name}' for paging.");
                    }
                }
            }
        }
    }

    private static void ValidateResults(ArchitectModel model, bool isWholeSolution, List<string> errors)
    {
        var entities = model.Features.SelectMany(f => f.Entities).Select(e => e.Name).ToHashSet(StringComparer.Ordinal);
        void CheckShape(string owner, string? returns, List<ParamModel> resultFields)
        {
            if (returns is not null && isWholeSolution && !entities.Contains(returns))
            {
                errors.Add($"{owner}: returns '{returns}', but '{returns}' is not an entity in this spec.{RenamedTo(model, returns)}");
            }

            foreach (var duplicate in resultFields.GroupBy(f => f.Name, StringComparer.Ordinal).Where(g => g.Count() > 1))
            {
                errors.Add($"{owner}: returns '{duplicate.Key}' more than once.");
            }
        }

        foreach (var feature in model.Features)
        {
            foreach (var command in feature.Commands.Where(c => c.EntityName is null))
            {
                var owner = $"command '{feature.Name}.{command.Name}'";
                var declared = command.Returns is not null || command.ResultFields.Count > 0;
                CheckShape(owner, command.Returns, command.ResultFields);

                if (command.IsCollection && !declared)
                {
                    errors.Add($"{owner}: a collection must say what it returns: an entity ('returns: Invoice') or a list of fields.");
                }
                else if (declared && command.Kind == CommandKind.Delete)
                {
                    errors.Add($"{owner}: a delete answers 204 without a body, so it can't have 'returns'; remove it, or use 'kind: update'.");
                }
                else if (declared && command.Kind == CommandKind.Create
                    && (command.IsCollection || (command.Returns is null && command.ResultFields.All(f => f.Name != "Id"))))
                {
                    errors.Add($"{owner}: a create answers 201, and its Location header is made from the result's Id; return one item with an Id ('returns: [Id: Guid, ...]'), or use 'kind: action' when nothing is stored.");
                }
                else if (!declared && command.Kind == CommandKind.Action)
                {
                    errors.Add($"{owner}: an action must say what it returns: an entity ('returns: Invoice') or a list of fields.");
                }
            }

            foreach (var query in feature.Queries.Where(q => q.EntityName is null))
            {
                var owner = $"query '{feature.Name}.{query.Name}'";
                CheckShape(owner, query.Returns, query.ResultFields);

                if ((query.IsCollection || query.IsPaged) && query.Returns is null && query.ResultFields.Count == 0)
                {
                    errors.Add($"{owner}: a collection or paged query must say what it returns: an entity ('returns: Invoice') or a list of fields.");
                }

                if (query.IsPaged && query.Params.Any(p => p.Name is "Page" or "PageSize"))
                {
                    errors.Add($"{owner}: remove the Page and PageSize params; 'paged' adds Page and PageSize itself.");
                }
            }
        }
    }

    private static void ValidateQueries(FeatureModel feature, List<string> errors)
    {
        var queryNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var query in feature.Queries)
        {
            if (!queryNames.Add(query.Name))
            {
                errors.Add($"duplicate query '{query.Name}' in feature '{feature.Name}'.");
            }

            var paramNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var param in query.Params)
            {
                if (!paramNames.Add(param.Name))
                {
                    errors.Add($"duplicate param '{param.Name}' on query '{feature.Name}.{query.Name}'.");
                }
            }
        }
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex Identifier();
}
