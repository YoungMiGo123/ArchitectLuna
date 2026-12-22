using System.Globalization;
using System.Text.Json;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Core.Generation;

/// <summary>A field's <c>default</c> as C# code.</summary>
public static class FieldDefaults
{
    public static readonly IReadOnlyList<string> Types = new[] { "string", "bool", "int", "long", "decimal", "double" };

    /// <summary>The constant to generate, or null when the field has no default or the text doesn't fit its type.</summary>
    public static string? Literal(FieldModel field)
    {
        var type = field.Type.Trim().TrimEnd('?');
        var text = field.Default;
        var culture = CultureInfo.InvariantCulture;
        const NumberStyles Whole = NumberStyles.AllowLeadingSign;
        const NumberStyles Fraction = Whole | NumberStyles.AllowDecimalPoint;

        if (field.Values is not null)
        {
            return text is not null && field.Values.Contains(text) ? $"{type}.{text}" : null;
        }

        return type switch
        {
            _ when text is null => null,
            "string" => JsonSerializer.Serialize(text),
            "bool" => text is "true" or "false" ? text : null,
            "int" => int.TryParse(text, Whole, culture, out var v) ? v.ToString(culture) : null,
            "long" => long.TryParse(text, Whole, culture, out var v) ? v.ToString(culture) + "L" : null,
            "decimal" => decimal.TryParse(text, Fraction, culture, out var v) ? v.ToString(culture) + "m" : null,
            "double" => double.TryParse(text, Fraction, culture, out var v) && double.IsFinite(v) ? v.ToString(culture) + "d" : null,
            _ => null,
        };
    }

    /// <summary>
    /// What a field holds when nobody sets it: a new entity's read-only field, and rows and documents from
    /// before the field existed. A required enum always needs a valid value. Null when C#'s own will do.
    /// </summary>
    public static string? InitialValue(FieldModel field) =>
        Literal(field) ?? (field.Values is { Count: > 0 } values && !field.Type.EndsWith('?') ? $"{field.Type}.{values[0]}" : null);
}
