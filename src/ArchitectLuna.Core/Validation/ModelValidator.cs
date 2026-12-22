using System.Text.RegularExpressions;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Core.Validation;

public static partial class ModelValidator
{
    private static readonly string[] KnownAdapters = { "mediator", "wolverine" };

    public static ValidationResult Validate(ArchitectModel model)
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
