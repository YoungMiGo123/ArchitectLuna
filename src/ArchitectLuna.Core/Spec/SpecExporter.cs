using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Spec;

/// <summary>
/// The reverse of <see cref="SpecModelBuilder"/>: turns an existing Intent Model into the spec a
/// person would have written for it (`spec export`), so a project built with the `add` command
/// chain can switch to the spec workflow. CRUD operations synthesized from an entity are left out
/// (they come back from the entity), and the <c>Id</c> field <see cref="Editing.ModelEditor"/>
/// adds to bespoke update/delete commands is dropped, so applying the exported spec to the same
/// project adds and removes nothing.
/// </summary>
public static class SpecExporter
{
    /// <param name="persistence">The spec value naming <paramref name="model"/>'s provider (the CLI maps it).</param>
    /// <param name="framework">Read from the solution's Directory.Build.props by the CLI.</param>
    /// <param name="solutionFormat">Read from the solution file by the CLI.</param>
    public static SolutionSpec Export(ArchitectModel model, string persistence, string framework, string solutionFormat) =>
        new(
            Solution: model.SolutionName,
            Adapter: model.Adapter,
            Persistence: persistence,
            Architecture: SpecModelBuilder.ToSpecValue(model.Layout),
            ApiStyle: SpecModelBuilder.ToSpecValue(model.ApiStyle),
            Framework: framework,
            SolutionFormat: solutionFormat,
            DatabaseApplyMode: DatabaseApplyModeParser.ToKebabCase(model.Database.ApplyMode),
            Features: model.Features.Select(ExportFeature).ToList())
        { ApiVersion = model.ApiVersion, Extensions = SpecExtensions.FromModel(model.Extensions) };

    private static FeatureSpec ExportFeature(FeatureModel feature) =>
        new FeatureSpec(
            feature.Name,
            feature.Entities.Select(e => new EntitySpec(e.Name, e.Fields.Select(ToFieldSpec).ToList(), e.Behaviours, NoOverlap: e.NoOverlap is { } o ? new NoOverlapSpec(o.From, o.To, o.Per, o.EndTaken) : null) { Extensions = SpecExtensions.FromModel(e.Extensions) }).ToList(),
            feature.Commands.Where(c => c.EntityName is null).Select(ExportCommand).ToList(),
            feature.Queries.Where(q => q.EntityName is null)
                .Select(q => new QuerySpec(
                    q.Name,
                    ToParamSpecs(q.Params),
                    q.Route,
                    q.Returns,
                    q.Returns is null && q.ResultFields.Count > 0 ? ToParamSpecs(q.ResultFields) : null,
                    Collection: q.IsCollection && !q.IsPaged,
                    Paged: q.IsPaged) { Extensions = SpecExtensions.FromModel(q.Extensions) })
                .ToList(),
            feature.Module) { Extensions = SpecExtensions.FromModel(feature.Extensions) };

    private static List<ParamSpec> ToParamSpecs(IEnumerable<ParamModel> fields) =>
        fields.Select(p => new ParamSpec(p.Name, p.Type, p.Rules.ToList())).ToList();

    private static CommandSpec ExportCommand(CommandModel command)
    {
        var fields = command.Kind switch
        {
            CommandKind.Delete => new List<FieldModel>(),
            CommandKind.Update when command.Fields.Count > 0 && IsInjectedId(command.Fields[0]) => command.Fields.Skip(1).ToList(),
            _ => command.Fields,
        };

        var kind = command.Kind switch
        {
            CommandKind.Update => "update",
            CommandKind.Delete => "delete",
            CommandKind.Action => "action",
            _ => "create",
        };

        return new CommandSpec(
            command.Name,
            kind,
            fields.Select(ToFieldSpec).ToList(),
            command.Route,
            command.Returns,
            command.Returns is null && command.ResultFields.Count > 0 ? ToParamSpecs(command.ResultFields) : null,
            command.IsCollection) { Extensions = SpecExtensions.FromModel(command.Extensions) };
    }

    private static bool IsInjectedId(FieldModel field) => field is { Name: "Id", Type: "Guid", Rules.Count: 0 };

    private static FieldSpec ToFieldSpec(FieldModel field) => new(field.Name, field.Type, field.Rules.ToList(), field.ReadOnly, field.References, field.Unique, field.Values?.ToList(), field.Default, Index: field.Index);
}
