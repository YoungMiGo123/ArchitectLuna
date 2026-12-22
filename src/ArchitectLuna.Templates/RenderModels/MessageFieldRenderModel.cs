using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Templates.RenderModels;

/// <summary>
/// A name+type pair used to render constructor parameters for a message or its result.
/// </summary>
public sealed class MessageFieldRenderModel
{
    public required string Name { get; init; }

    public required string Type { get; init; }

    /// <summary>
    /// Optional C# default value for the record parameter (e.g. "20"). Makes the field optional
    /// when bound from the query string — only valid on trailing fields.
    /// </summary>
    public string? DefaultValue { get; init; }

    /// <summary>JSON that leaves the field out is refused, instead of giving it C#'s default value.</summary>
    public bool JsonRequired { get; init; }

    /// <summary>
    /// A request's body. A field with a default may be left out, except from a CRUD Update: that replaces the
    /// whole row, so a value nobody sent would silently overwrite the stored one.
    /// </summary>
    public static IReadOnlyList<MessageFieldRenderModel> ForRequest(CommandModel command)
    {
        var replacesRow = command is { EntityName: not null, Kind: CommandKind.Update };
        return command.Fields
            .Where(f => command.Kind != CommandKind.Update || f.Name != "Id")
            .Select(f => new MessageFieldRenderModel
            {
                Name = f.Name,
                Type = f.Type,
                DefaultValue = replacesRow ? null : FieldDefaults.Literal(f),
                JsonRequired = replacesRow && f.Default is not null,
            })
            .OrderBy(f => f.DefaultValue is not null) // C# wants optional parameters last
            .ToList();
    }
}
