using ArchitectLuna.Core.Editing;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Validation;

namespace ArchitectLuna.Core.Spec;

/// <summary>Outcome of <see cref="SpecModelBuilder.Build"/>: the model, or every error found.</summary>
public sealed record SpecBuildResult(ArchitectModel? Model, IReadOnlyList<string> Errors)
{
    public bool Success => Model is not null && Errors.Count == 0;
}

/// <summary>
/// Turns a <see cref="SolutionSpec"/> into the Intent Model by replaying, onto an empty model, the
/// exact <see cref="ModelEditor"/> operations the `add` commands perform: <c>AddFeature</c>, then
/// per feature <c>AddEntity</c> (which synthesizes CRUD through <see cref="CrudSynthesizer"/>),
/// <c>AddCommand</c> and <c>AddQuery</c>, in spec order. A spec-built model is therefore identical
/// to one built by hand with the same inputs, and the same spec always yields the same model.
/// The result is checked with <see cref="ModelValidator"/> (duplicates, route clashes) so nothing
/// invalid reaches the generators.
/// </summary>
public static class SpecModelBuilder
{
    /// <param name="persistence">
    /// The persistence provider the spec's <c>persistence</c> value names. The CLI resolves it
    /// through its registry, because Core doesn't know provider names (AGENTS.md invariant 2).
    /// </param>
    /// <param name="isWholeSolution">False for one feature checked on its own; see <see cref="ModelValidator.Validate"/>.</param>
    public static SpecBuildResult Build(SolutionSpec spec, PersistenceProvider persistence, int schemaVersion = 1, bool isWholeSolution = true)
    {
        var model = new ArchitectModel
        {
            SchemaVersion = schemaVersion,
            SolutionName = spec.Solution,
            Namespace = spec.Solution,
            Adapter = spec.Adapter,
            Persistence = persistence,
            ApiStyle = ParseApiStyle(spec.ApiStyle),
            Layout = ParseLayout(spec.Architecture),
            Database = new DatabaseSettings { ApplyMode = DatabaseApplyModeParser.Parse(spec.DatabaseApplyMode) },
            ApiVersion = spec.ApiVersion ?? SolutionSpec.DefaultApiVersion,
            Features = new List<FeatureModel>(),
            Extensions = SpecExtensions.ToModel(spec.Extensions),
        };

        var errors = new List<string>();
        void Apply(EditResult result, string where)
        {
            if (!result.Success)
            {
                errors.Add($"{where}: {result.Error}");
            }
        }

        foreach (var feature in spec.Features)
        {
            var featureAdded = ModelEditor.AddFeature(model, feature.Name, feature.Module);
            Apply(featureAdded, $"feature '{feature.Name}'");
            if (!featureAdded.Success)
            {
                continue;
            }

            model.Features.Last(f => f.Name == feature.Name).Extensions = SpecExtensions.ToModel(feature.Extensions);

            foreach (var entity in feature.Entities)
            {
                var duplicateField = entity.Fields.GroupBy(f => f.Name).FirstOrDefault(g => g.Count() > 1);
                if (duplicateField is not null)
                {
                    errors.Add($"entity '{feature.Name}.{entity.Name}': field '{duplicateField.Key}' is listed more than once.");
                    continue;
                }

                Apply(
                    ModelEditor.AddEntity(model, feature.Name, new EntityModel { Name = entity.Name, Fields = ToFields(entity.Fields), Behaviours = entity.Behaviours?.ToList(), RenamedFrom = entity.RenamedFrom, NoOverlap = entity.NoOverlap is { } o ? new NoOverlapModel { From = o.From, To = o.To, Per = o.Per, EndTaken = o.EndTaken } : null, Extensions = SpecExtensions.ToModel(entity.Extensions) }),
                    $"entity '{feature.Name}.{entity.Name}'");
            }

            foreach (var command in feature.Commands)
            {
                Apply(
                    ModelEditor.AddCommand(model, feature.Name, new CommandModel
                    {
                        Name = command.Name,
                        Kind = ParseKind(command.Kind),
                        Fields = ToFields(command.Fields),
                        Route = command.Route,
                        Returns = command.Returns,
                        ResultFields = ToParams(command.ResultFields ?? Array.Empty<ParamSpec>()),
                        IsCollection = command.Collection,
                        Extensions = SpecExtensions.ToModel(command.Extensions),
                    }),
                    $"command '{feature.Name}.{command.Name}'");
            }

            foreach (var query in feature.Queries)
            {
                Apply(
                    ModelEditor.AddQuery(model, feature.Name, new QueryModel
                    {
                        Name = query.Name,
                        Params = ToParams(query.Params),
                        Route = query.Route,
                        Returns = query.Returns,
                        ResultFields = ToParams(query.ResultFields ?? Array.Empty<ParamSpec>()),
                        IsCollection = query.Collection || query.Paged,
                        IsPaged = query.Paged,
                        Extensions = SpecExtensions.ToModel(query.Extensions),
                    }),
                    $"query '{feature.Name}.{query.Name}'");
            }
        }

        // Only now: an operation can return an entity from a later feature.
        ModelEditor.RefreshReturns(model);

        if (errors.Count == 0)
        {
            errors.AddRange(ModelValidator.Validate(model, isWholeSolution).Errors);
        }

        return errors.Count == 0 ? new SpecBuildResult(model, Array.Empty<string>()) : new SpecBuildResult(null, errors);
    }

    public static SolutionLayout ParseLayout(string architecture) =>
        architecture == "vertical-slice" ? SolutionLayout.VerticalSlice : SolutionLayout.CleanArchitecture;

    public static ApiStyle ParseApiStyle(string apiStyle) =>
        apiStyle == "controllers" ? ApiStyle.Controllers : ApiStyle.MinimalApi;

    public static string ToSpecValue(SolutionLayout? layout) =>
        layout == SolutionLayout.VerticalSlice ? "vertical-slice" : "clean-architecture";

    public static string ToSpecValue(ApiStyle apiStyle) =>
        apiStyle == ApiStyle.Controllers ? "controllers" : "minimal-api";

    private static CommandKind ParseKind(string kind) => kind switch
    {
        "update" => CommandKind.Update,
        "delete" => CommandKind.Delete,
        "action" => CommandKind.Action,
        _ => CommandKind.Create,
    };

    private static List<ParamModel> ToParams(IEnumerable<ParamSpec> fields) =>
        fields.Select(p => new ParamModel { Name = p.Name, Type = p.Type, Rules = p.Rules?.ToList() ?? new List<string>() }).ToList();

    private static List<FieldModel> ToFields(IEnumerable<FieldSpec> fields) =>
        fields.Select(f => new FieldModel { Name = f.Name, Type = f.Type, Values = f.Values?.ToList(), Default = f.Default, Rules = f.Rules.ToList(), ReadOnly = f.ReadOnly, References = f.References, Unique = f.Unique, Index = f.Index, RenamedFrom = f.RenamedFrom }).ToList();
}
