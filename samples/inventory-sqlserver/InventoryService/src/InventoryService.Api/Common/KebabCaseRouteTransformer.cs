using System.Text.RegularExpressions;

namespace InventoryService.Api.Common;

/// <summary>Kebab-cases route tokens: "LineItems" → "line-items", used for api/[controller].</summary>
public sealed partial class KebabCaseRouteTransformer : IOutboundParameterTransformer
{
    public string? TransformOutbound(object? value) =>
        value is null ? null : WordBoundary().Replace(value.ToString()!, "-").Replace('_', '-').ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();
}
