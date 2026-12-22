using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Naming;

/// <summary>
/// Infers the HTTP route for a command or query. Shared by every adapter, so the HTTP surface is
/// identical regardless of Mediator/Wolverine or Minimal API/controllers.
///
/// Rules (an explicit <c>Route</c> on the command/query always wins):
/// <list type="bullet">
///   <item>Entity-backed CRUD for a feature's <b>first</b> entity (or a feature with no entities)
///   uses the feature segment: <c>/api/invoices</c>, <c>/api/invoices/{id}</c>.</item>
///   <item>Entity-backed CRUD for any <b>later</b> entity in the same feature nests under the
///   feature with the entity's plural: <c>/api/invoices/line-items</c>,
///   <c>/api/invoices/line-items/{id}</c>. Without this, two entities in one feature both mapped
///   <c>POST /api/invoices</c> and the generated API threw AmbiguousMatchException at runtime.
///   Adding a second entity never changes the first entity's routes.</item>
///   <item>Hand-authored (non-entity) commands/queries in a feature that has entities get their
///   own kebab-cased name in the route (<c>PUT /api/invoices/{id}/void-invoice</c>) so they
///   can't shadow the CRUD routes. In a feature with no entities they keep the plain feature
///   route, as before.</item>
/// </list>
/// <see cref="FindCollisions"/> catches anything these rules can't (e.g. two explicit routes).
/// </summary>
public static class RouteInference
{
    public static string CommandRoute(FeatureModel feature, CommandModel command)
    {
        if (command.Route is not null)
        {
            return command.Route;
        }

        var hasId = command.Kind is CommandKind.Update or CommandKind.Delete;

        if (IsBespokeInEntityFeature(feature, command.EntityName))
        {
            var featureSegment = NamingConventions.ToKebabCase(feature.Name);
            var name = NamingConventions.ToKebabCase(command.Name);
            return hasId
                ? $"/api/{featureSegment}/{{id}}/{name}"
                : $"/api/{featureSegment}/{name}";
        }

        var baseRoute = BaseRoute(feature, command.EntityName);
        return hasId ? $"{baseRoute}/{{id}}" : baseRoute;
    }

    public static string QueryRoute(FeatureModel feature, QueryModel query)
    {
        if (query.Route is not null)
        {
            return query.Route;
        }

        var singleIdParam = query.Params.Count == 1 && query.Params[0].Name.EndsWith("Id", StringComparison.Ordinal);

        if (IsBespokeInEntityFeature(feature, query.EntityName))
        {
            var featureSegment = NamingConventions.ToKebabCase(feature.Name);
            var name = NamingConventions.ToKebabCase(query.Name);
            return singleIdParam
                ? $"/api/{featureSegment}/{name}/{{{NamingConventions.ToCamelCase(query.Params[0].Name)}}}"
                : $"/api/{featureSegment}/{name}";
        }

        var baseRoute = BaseRoute(feature, query.EntityName);

        if (query.Params.Count == 0)
        {
            return baseRoute;
        }

        if (singleIdParam)
        {
            var routeParam = NamingConventions.ToCamelCase(query.Params[0].Name);
            return $"{baseRoute}/{{{routeParam}}}";
        }

        return $"{baseRoute}/{NamingConventions.ToKebabCase(query.Name)}";
    }

    /// <summary>
    /// Every (HTTP method, route) pair claimed by more than one command/query across the model,
    /// formatted as readable error messages. Routes are compared case-insensitively with route
    /// parameter names ignored, matching how ASP.NET Core would treat them as ambiguous.
    /// </summary>
    public static IReadOnlyList<string> FindCollisions(ArchitectModel model)
    {
        var claims = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        void Claim(string method, string route, string owner)
        {
            var key = $"{method} {NormalizeForComparison(route)}";
            if (!claims.TryGetValue(key, out var owners))
            {
                owners = new List<string>();
                claims[key] = owners;
            }

            owners.Add($"{owner} ({method} {route})");
        }

        foreach (var feature in model.Features)
        {
            foreach (var command in feature.Commands)
            {
                Claim(HttpMethod(command.Kind), CommandRoute(feature, command), $"{feature.Name}.{command.Name}");
            }

            foreach (var query in feature.Queries)
            {
                Claim("GET", QueryRoute(feature, query), $"{feature.Name}.{query.Name}");
            }
        }

        return claims.Values
            .Where(owners => owners.Count > 1)
            .Select(owners => $"route clash: {string.Join(" and ", owners)} map to the same HTTP route. Rename one, move it to another feature, or give it an explicit route.")
            .ToList();
    }

    /// <summary>
    /// The controller class (without the <c>Controller</c> suffix) that holds every command and
    /// query of a feature in the controllers API style: the feature name itself, e.g.
    /// <c>Invoices</c> → <c>InvoicesController</c>. Its <c>[Route("api/[controller]")]</c>, with the
    /// generated kebab-case route-token transformer, resolves to <see cref="ControllerPrefix"/>.
    /// </summary>
    public static string ControllerName(FeatureModel feature) => feature.Name;

    /// <summary>The route every action of a feature's controller sits under: <c>/api/{feature-kebab}</c>.</summary>
    public static string ControllerPrefix(FeatureModel feature) => $"/api/{NamingConventions.ToKebabCase(feature.Name)}";

    /// <summary>
    /// An action's route template relative to its feature controller's prefix, so the controller's
    /// absolute URLs equal the Minimal API ones: <c>/api/invoices</c> → <c>""</c>,
    /// <c>/api/invoices/{id}</c> → <c>"{id}"</c>. A route outside the prefix (an explicit
    /// <c>route:</c> in the spec) stays absolute (leading <c>/</c>), which ASP.NET treats as
    /// overriding the controller's prefix.
    /// </summary>
    public static string ControllerActionTemplate(FeatureModel feature, string absoluteRoute)
    {
        var prefix = ControllerPrefix(feature);
        if (string.Equals(absoluteRoute.TrimEnd('/'), prefix, StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return absoluteRoute.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase)
            ? absoluteRoute[(prefix.Length + 1)..]
            : "/" + absoluteRoute.TrimStart('/');
    }

    public static string HttpMethod(CommandKind kind) => kind switch
    {
        CommandKind.Update => "PUT",
        CommandKind.Delete => "DELETE",
        _ => "POST",
    };

    private static string BaseRoute(FeatureModel feature, string? entityName)
    {
        var featureSegment = NamingConventions.ToKebabCase(feature.Name);
        if (entityName is null || IsPrimaryEntity(feature, entityName))
        {
            return $"/api/{featureSegment}";
        }

        return $"/api/{featureSegment}/{NamingConventions.ToKebabCase(NamingConventions.Pluralize(entityName))}";
    }

    private static bool IsPrimaryEntity(FeatureModel feature, string entityName)
    {
        var index = feature.Entities.FindIndex(e => string.Equals(e.Name, entityName, StringComparison.Ordinal));
        return index <= 0; // first entity, or not found (keep the historical feature route)
    }

    private static bool IsBespokeInEntityFeature(FeatureModel feature, string? entityName) =>
        entityName is null && feature.Entities.Count > 0;

    private static string NormalizeForComparison(string route)
    {
        var segments = route.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.StartsWith('{') && s.EndsWith('}') ? "{}" : s.ToLowerInvariant());
        return "/" + string.Join('/', segments);
    }
}
