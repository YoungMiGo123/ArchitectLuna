using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Editing;

/// <summary>
/// The single owner of Intent Model mutations and their ordering rules (see
/// docs/requirements/001-implementation-architecture.md §Ordering Rules): a feature must exist
/// before entities/commands/queries can be added to it, entity-backed CRUD requires the entity,
/// bespoke commands/queries are allowed without one, and duplicates fail without touching the
/// model. The CLI and UI are thin presenters over these methods, so the rules are enforced (and
/// unit-testable) in one place regardless of which front end performs the edit. A failed edit
/// never partially mutates the model.
/// </summary>
public static class ModelEditor
{
    public static EditResult AddFeature(ArchitectModel model, string name, string? module = null)
    {
        if (model.Features.Any(f => f.Name == name))
        {
            return EditResult.Fail($"Feature '{name}' already exists.");
        }

        model.Features.Add(new FeatureModel { Name = name, Module = module });
        return EditResult.Ok();
    }

    public static EditResult AddEntity(ArchitectModel model, string featureName, EntityModel entity)
    {
        var feature = model.Features.FirstOrDefault(f => f.Name == featureName);
        if (feature is null)
        {
            return EditResult.Fail($"Feature '{featureName}' does not exist. Run 'architect-luna add feature {featureName}' first.");
        }

        if (feature.Entities.Any(e => e.Name == entity.Name))
        {
            return EditResult.Fail($"Entity '{entity.Name}' already exists in feature '{featureName}'.");
        }

        var (commands, queries) = CrudSynthesizer.SynthesizeCrud(entity);

        var collisions = commands.Select(c => c.Name).Where(n => feature.Commands.Any(c => c.Name == n))
            .Concat(queries.Select(q => q.Name).Where(n => feature.Queries.Any(q => q.Name == n)))
            .ToList();

        if (collisions.Count > 0)
        {
            return EditResult.Fail(
                $"Cannot add entity '{entity.Name}': it would generate command/query names that already exist in feature '{featureName}': {string.Join(", ", collisions)}.");
        }

        feature.Entities.Add(entity);
        feature.Commands.AddRange(commands);
        feature.Queries.AddRange(queries);
        return EditResult.Ok(commands.Select(c => c.Name).Concat(queries.Select(q => q.Name)).ToList());
    }

    /// <summary>
    /// Synthesizes any missing standard CRUD operations for an entity that already exists —
    /// `add entity` already does this at creation time, so this exists for recovering deleted
    /// operations and, more importantly, to fail with actionable guidance when the entity is
    /// missing (Ordering Rule 3: CRUD requires an entity).
    /// </summary>
    public static EditResult AddCrud(ArchitectModel model, string featureName, string entityName)
    {
        var feature = model.Features.FirstOrDefault(f => f.Name == featureName);
        if (feature is null)
        {
            return EditResult.Fail($"Feature '{featureName}' does not exist. Run 'architect-luna add feature {featureName}' first.");
        }

        var entity = feature.Entities.FirstOrDefault(e => e.Name == entityName);
        if (entity is null)
        {
            return EditResult.Fail(
                $"Entity '{entityName}' does not exist in feature '{featureName}'. Create the entity first: " +
                $"architect-luna add entity {featureName} {entityName} --field Name:Type");
        }

        var (commands, queries) = CrudSynthesizer.SynthesizeCrud(entity);
        var missingCommands = commands.Where(c => feature.Commands.All(existing => existing.Name != c.Name)).ToList();
        var missingQueries = queries.Where(q => feature.Queries.All(existing => existing.Name != q.Name)).ToList();

        feature.Commands.AddRange(missingCommands);
        feature.Queries.AddRange(missingQueries);
        return EditResult.Ok(missingCommands.Select(c => c.Name).Concat(missingQueries.Select(q => q.Name)).ToList());
    }

    /// <summary>
    /// Bespoke commands are deliberately allowed without an entity (Ordering Rule 4) — not every
    /// operation is entity-backed. Delete commands take no caller-supplied fields (the id binds
    /// from the route); update commands get an Id field injected when the caller didn't supply one.
    /// </summary>
    public static EditResult AddCommand(ArchitectModel model, string featureName, string name, CommandKind kind, List<FieldModel> fields, string? route = null) =>
        AddCommand(model, featureName, new CommandModel { Name = name, Kind = kind, Fields = new List<FieldModel>(fields), Route = route });

    /// <inheritdoc cref="AddCommand(ArchitectModel, string, string, CommandKind, List{FieldModel}, string?)"/>
    public static EditResult AddCommand(ArchitectModel model, string featureName, CommandModel command)
    {
        var feature = model.Features.FirstOrDefault(f => f.Name == featureName);
        if (feature is null)
        {
            return EditResult.Fail($"Feature '{featureName}' does not exist. Run 'architect-luna add feature {featureName}' first.");
        }

        if (feature.Commands.Any(c => c.Name == command.Name))
        {
            return EditResult.Fail($"Command '{command.Name}' already exists in feature '{featureName}'.");
        }

        if (command.Kind == CommandKind.Delete && command.Fields.Count > 0)
        {
            return EditResult.Fail("A delete command takes no --field values — it only binds the id from the route.");
        }

        if (command.Kind is CommandKind.Update or CommandKind.Delete && command.Fields.All(f => f.Name != "Id"))
        {
            command.Fields.Insert(0, new FieldModel { Name = "Id", Type = "Guid" });
        }

        feature.Commands.Add(command);
        return EditResult.Ok();
    }

    /// <summary>
    /// Adds a field to an entity that already exists (docs/requirements/003-improvements.md §2.1,
    /// §7). The entity's fields are the source every dependent command/query field list is
    /// synthesized from (see <see cref="CrudSynthesizer"/>), so appending here and then
    /// re-running the standard `generate` pipeline is what re-renders the entity class,
    /// persistence config, validators, mappings, and handlers for every command/query that
    /// carries this field — there is no separate "sync" data path to keep in step.
    /// </summary>
    public static EditResult AddFieldToEntity(ArchitectModel model, string featureName, string entityName, FieldModel field)
    {
        var feature = model.Features.FirstOrDefault(f => f.Name == featureName);
        if (feature is null)
        {
            return EditResult.Fail($"Feature '{featureName}' does not exist. Run 'architect-luna add feature {featureName}' first.");
        }

        var entity = feature.Entities.FirstOrDefault(e => e.Name == entityName);
        if (entity is null)
        {
            return EditResult.Fail(
                $"Entity '{entityName}' does not exist in feature '{featureName}'. Create the entity first: " +
                $"architect-luna add entity {featureName} {entityName} --field Name:Type");
        }

        if (entity.Fields.Any(f => f.Name == field.Name))
        {
            return EditResult.Fail($"Field '{field.Name}' already exists on entity '{entityName}'.");
        }

        entity.Fields.Add(field);

        // Every CRUD-synthesized command/query that carries this entity's fields picks up the
        // new field too, so the standard `generate` pipeline (re-rendering from the model) keeps
        // every dependent artifact in sync once this edit is saved — see CrudSynthesizer for how
        // those command/query field lists are derived from EntityModel.Fields.
        foreach (var command in feature.Commands.Where(c => !field.ReadOnly && c.EntityName == entityName && c.Kind != CommandKind.Delete))
        {
            if (command.Fields.All(f => f.Name != field.Name))
            {
                // A fresh instance per command, not the same reference as entity.Fields' entry —
                // sharing one FieldModel instance across multiple model lists would make the YAML
                // serializer emit anchors/aliases for what should read as independent field lists.
                command.Fields.Add(new FieldModel { Name = field.Name, Type = field.Type, Rules = new List<string>(field.Rules) });
            }
        }

        // GetById/GetAll (CrudSynthesizer) return the entity's fields via ResultFields, not
        // Params, so the new field must join every entity-backed query's result shape too.
        foreach (var query in feature.Queries.Where(q => q.EntityName == entityName))
        {
            if (query.ResultFields.All(f => f.Name != field.Name))
            {
                query.ResultFields.Add(new ParamModel { Name = field.Name, Type = field.Type });
            }
        }

        RefreshReturns(model);
        return EditResult.Ok();
    }

    /// <summary>
    /// Fills in the result fields of every command and query that returns an entity (<see cref="QueryModel.Returns"/>)
    /// from that entity's current fields. An unknown entity is left for <c>ModelValidator</c> to report.
    /// </summary>
    public static void RefreshReturns(ArchitectModel model)
    {
        var entities = model.Features.SelectMany(f => f.Entities).ToLookup(e => e.Name, StringComparer.Ordinal);
        var results = model.Features.SelectMany(f => f.Queries).Select(q => (q.Returns, q.ResultFields))
            .Concat(model.Features.SelectMany(f => f.Commands).Select(c => (c.Returns, c.ResultFields)));
        foreach (var (returns, resultFields) in results.Where(r => r.Returns is not null))
        {
            resultFields.Clear();
            if (entities[returns!].FirstOrDefault() is { } entity)
            {
                resultFields.Add(new ParamModel { Name = "Id", Type = "Guid" });
                resultFields.AddRange(entity.Fields.Select(f => new ParamModel { Name = f.Name, Type = f.Type }));
            }
        }
    }

    /// <summary>Bespoke queries are deliberately allowed without an entity (Ordering Rule 4).</summary>
    public static EditResult AddQuery(ArchitectModel model, string featureName, string name, List<ParamModel> parameters, string? route = null) =>
        AddQuery(model, featureName, new QueryModel { Name = name, Params = parameters, Route = route });

    public static EditResult AddQuery(ArchitectModel model, string featureName, QueryModel query)
    {
        var feature = model.Features.FirstOrDefault(f => f.Name == featureName);
        if (feature is null)
        {
            return EditResult.Fail($"Feature '{featureName}' does not exist. Run 'architect-luna add feature {featureName}' first.");
        }

        if (feature.Queries.Any(q => q.Name == query.Name))
        {
            return EditResult.Fail($"Query '{query.Name}' already exists in feature '{featureName}'.");
        }

        feature.Queries.Add(query);
        return EditResult.Ok();
    }
}
