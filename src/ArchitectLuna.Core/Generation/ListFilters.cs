using System.Text;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Core.Generation;

/// <summary>
/// The optional query-string filters on an entity's paged list: one per link to another entity
/// (<see cref="FieldModel.References"/>), so <c>GET /vehicles?customerId=...</c> lists one customer's
/// vehicles (docs/plans/020-filter-lists-by-link.md). Like Page and PageSize they never join
/// <see cref="QueryModel.Params"/>, so they don't change the route.
/// </summary>
public static class ListFilters
{
    /// <summary>Locals a paged list body already declares; a filter named like one gets a suffix.</summary>
    private static readonly HashSet<string> TakenLocals = new(StringComparer.Ordinal)
    {
        "page", "pageSize", "query", "all", "totalCount", "entities", "entity", "items", "message", "cancellationToken",
    };

    /// <summary>The fields an entity's list can be filtered by; empty for any query but a CRUD GetAll.</summary>
    public static IReadOnlyList<FieldModel> For(EntityModel? entity, QueryModel query) =>
        entity is not null && query is { IsPaged: true } && query.EntityName == entity.Name
            ? entity.Fields.Where(f => f.References is not null).ToList()
            : Array.Empty<FieldModel>();

    /// <summary>The filters for a query, looking its entity up in the feature; empty for a bespoke query.</summary>
    public static IReadOnlyList<FieldModel> For(FeatureModel feature, QueryModel query) =>
        For(feature.Entities.FirstOrDefault(e => e.Name == query.EntityName), query);

    /// <summary>The filter's type on the query message: always optional, whether the link is or not.</summary>
    public static string ParameterType(FieldModel field) => field.Type.TrimEnd('?') + "?";

    /// <summary>
    /// C# that narrows <paramref name="variable"/> (an <c>IQueryable</c> or <c>IEnumerable</c> of the
    /// entity) by each filter the request sent. An empty filter leaves the list as it is.
    /// </summary>
    public static string Apply(IReadOnlyList<FieldModel> filters, string variable)
    {
        var sb = new StringBuilder();
        foreach (var field in filters)
        {
            var local = NamingConventions.ToCamelCase(field.Name);
            if (TakenLocals.Contains(local))
            {
                local += "Filter";
            }

            sb.AppendLine($"if (message.{field.Name} is {{ }} {local})");
            sb.AppendLine("{");
            sb.AppendLine($"    {variable} = {variable}.Where(x => x.{field.Name} == {local});");
            sb.AppendLine("}");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
