using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Naming;

namespace ArchitectLuna.Core.Spec;

/// <summary>One HTTP endpoint a model produces: <c>POST /api/invoices</c> for <c>Invoices.CreateInvoice</c>.</summary>
/// <param name="Kind"><c>command</c> or <c>query</c>.</param>
/// <param name="Entity">The entity a CRUD operation belongs to; null for bespoke ones.</param>
public sealed record EndpointInfo(string Method, string Route, string Feature, string Operation, string Kind, string? Entity);

/// <summary>
/// Lists the HTTP surface of a model through the same <see cref="RouteInference"/> both adapters
/// use, so `plan` and `validate` show exactly the routes `apply` will generate.
/// </summary>
public static class EndpointList
{
    public static IReadOnlyList<EndpointInfo> From(ArchitectModel model)
    {
        var endpoints = new List<EndpointInfo>();
        foreach (var feature in model.Features)
        {
            foreach (var command in feature.Commands)
            {
                endpoints.Add(new EndpointInfo(
                    RouteInference.HttpMethod(command.Kind),
                    RouteInference.CommandRoute(feature, command, model.ApiVersion),
                    feature.Name,
                    command.Name,
                    "command",
                    command.EntityName));
            }

            foreach (var query in feature.Queries)
            {
                endpoints.Add(new EndpointInfo("GET", RouteInference.QueryRoute(feature, query, model.ApiVersion), feature.Name, query.Name, "query", query.EntityName));
            }
        }

        // Read like an API reference: per feature, by route, then GET, POST, PUT, DELETE.
        var featureOrder = model.Features.Select((f, i) => (f.Name, i)).ToDictionary(x => x.Name, x => x.i, StringComparer.Ordinal);
        return endpoints
            .OrderBy(e => featureOrder[e.Feature])
            .ThenBy(e => e.Route, StringComparer.Ordinal)
            .ThenBy(e => Array.IndexOf(MethodOrder, e.Method))
            .ToList();
    }

    private static readonly string[] MethodOrder = { "GET", "POST", "PUT", "PATCH", "DELETE" };
}
