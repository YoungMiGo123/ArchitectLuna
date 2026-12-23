using YamlDotNet.Serialization;

namespace ArchitectLuna.Core.Model;

/// <summary>
/// A single property on a command's payload.
/// </summary>
public sealed class FieldModel
{
    public required string Name { get; init; }

    /// <summary>A C# type, or <c>enum</c> with <see cref="Values"/>.</summary>
    public required string Type { get; set; }

    /// <summary>The names an <c>enum</c> field can have. Null for any other type.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public List<string>? Values { get; set; }

    /// <summary>
    /// The value, as written in the spec, of a field that a request left out. Quoted, so that the text
    /// "null" isn't read back as nothing.
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults, ScalarStyle = YamlDotNet.Core.ScalarStyle.DoubleQuoted)]
    public string? Default { get; init; }

    /// <summary>
    /// FluentValidation rule expressions applied to this field. Each entry is spliced directly
    /// after a leading '.' in the generated validator (e.g. "RuleFor(x => x.Field)" + "." + rule),
    /// so every entry must include its own trailing parentheses and arguments, e.g.
    /// "GreaterThan(0)", "MaximumLength(3)", "NotEmpty()". Do NOT omit the parens here and rely on
    /// the template to add them — that produces invalid double-call syntax like "GreaterThan(0)()".
    /// </summary>
    public List<string> Rules { get; init; } = new();

    /// <summary>
    /// Entity fields only: stored and returned by queries, but left out of Create and Update, so only
    /// a bespoke command's handler sets it (<c>CancelledAt</c>).
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public bool ReadOnly { get; init; }

    /// <summary>
    /// Entity fields only: the entity this id belongs to (<c>references: Customer</c>). Create and
    /// Update then check that it exists.
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public string? References { get; init; }

    /// <summary>Entity fields only: no two rows may have the same value. Empty values don't count.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public bool Unique { get; init; }

    /// <summary>
    /// Entity fields only: the name this field had before, so a rename keeps the column and its data
    /// (the migration renames it) instead of dropping one field and adding another (docs/plans/017).
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public string? RenamedFrom { get; init; }

    /// <summary>Entity fields only: the database gets a (non-unique) index on it, for fields you search or sort by.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public bool Index { get; init; }
}
