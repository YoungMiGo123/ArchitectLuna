using System.Text.RegularExpressions;

namespace CatalogService.Common;

/// <summary>[controller] for LineItemsController becomes "line-items".</summary>
public sealed partial class KebabCaseRouteTransformer : IOutboundParameterTransformer
{
    public string? TransformOutbound(object? value)
    {
        if (value?.ToString() is not { Length: > 0 } text)
        {
            return null;
        }

        var words = WordBoundary().Replace(text, " ").Split(new[] { ' ', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join('-', words).ToLowerInvariant();
    }

    [GeneratedRegex(@"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();
}
