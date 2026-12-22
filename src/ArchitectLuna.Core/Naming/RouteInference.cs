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
/// A feature in a module gets the module segment first: <c>/api/billing/invoices</c>.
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
                ? $"{ApiPrefix(feature)}/{featureSegment}/{{id}}/{name}"
                : $"{ApiPrefix(feature)}/{featureSegment}/{name}";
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
                ? $"{ApiPrefix(feature)}/{featureSegment}/{name}/{{{NamingConventions.ToCamelCase(query.Params[0].Name)}}}"
                : $"{ApiPrefix(feature)}/{featureSegment}/{name}";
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
            return $"{ApiPrefix(feature)}/{featureSegment}";
        }

        return $"{ApiPrefix(feature)}/{featureSegment}/{NamingConventions.ToKebabCase(NamingConventions.Pluralize(entityName))}";
    }

    /// <summary>
    /// The controller a command/query belongs to, i.e. its route group: a later entity's CRUD gets
    /// its own (<c>LineItemsController</c> for <c>/api/invoices/line-items</c>); everything else in
    /// the feature — the first entity's CRUD, bespoke and explicitly-routed operations — shares
    /// <c>{Feature}Controller</c>. Also the OpenAPI tag of the Minimal API style, so both styles
    /// group identically in Swagger.
    /// </summary>
    public static string ControllerName(FeatureModel feature, string? entityName) =>
        entityName is null || IsPrimaryEntity(feature, entityName)
            ? $"{feature.Name}Controller"
            : $"{NamingConventions.Pluralize(entityName)}Controller";

    /// <summary>
    /// The controller's class-level route template, ASP.NET style: <c>api/[controller]</c>,
    /// <c>api/billing/[controller]</c>, or for a later entity nested under its feature
    /// <c>api/billing/invoices/[controller]</c>. The generated app registers a kebab-case route
    /// token transformer, so <c>[controller]</c> for <c>LineItemsController</c> is <c>line-items</c>
    /// — the same segment <see cref="NamingConventions.ToKebabCase"/> gives — and the expanded
    /// route equals <see cref="ControllerBaseRoute"/>.
    /// </summary>
    public static string ControllerRouteTemplate(FeatureModel feature, string? entityName) =>
        $"{ControllerParentRoute(feature, entityName).TrimStart('/')}/[controller]";

    /// <summary><see cref="ControllerRouteTemplate"/> with <c>[controller]</c> expanded: <c>/api/billing/invoices</c>.</summary>
    public static string ControllerBaseRoute(FeatureModel feature, string? entityName) =>
        $"{ControllerParentRoute(feature, entityName)}/{NamingConventions.ToKebabCase(GroupName(feature, entityName))}";

    /// <summary>
    /// What an action's HTTP attribute carries, given the operation's full route: empty when it is
    /// the controller's base route (<c>[HttpPost]</c>), the remainder when it sits under it
    /// (<c>[HttpPut("{id}")]</c>, <c>[HttpGet("search")]</c>), or the full absolute route when an
    /// explicit <c>route:</c> leaves the controller's prefix (a leading "/" overrides it).
    /// </summary>
    public static string ActionRoute(FeatureModel feature, string? entityName, string fullRoute)
    {
        var baseRoute = ControllerBaseRoute(feature, entityName);
        if (string.Equals(fullRoute.TrimEnd('/'), baseRoute, StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return fullRoute.StartsWith(baseRoute + "/", StringComparison.OrdinalIgnoreCase)
            ? fullRoute[(baseRoute.Length + 1)..]
            : "/" + fullRoute.TrimStart('/');
    }

    private static string ControllerParentRoute(FeatureModel feature, string? entityName) =>
        entityName is null || IsPrimaryEntity(feature, entityName)
            ? ApiPrefix(feature)
            : $"{ApiPrefix(feature)}/{NamingConventions.ToKebabCase(feature.Name)}";

    /// <summary>The controller name without the "Controller" suffix ("Invoices").</summary>
    public static string GroupName(FeatureModel feature, string? entityName) =>
        ControllerName(feature, entityName)[..^"Controller".Length];

    private static string ApiPrefix(FeatureModel feature) =>
        feature.Module is null ? "/api" : $"/api/{NamingConventions.ToKebabCase(feature.Module)}";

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
