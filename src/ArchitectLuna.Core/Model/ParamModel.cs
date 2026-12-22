using YamlDotNet.Serialization;

namespace ArchitectLuna.Core.Model;

/// <summary>
/// A single query parameter.
/// </summary>
public sealed class ParamModel
{
    public required string Name { get; init; }

    public required string Type { get; init; }

    /// <summary>Query parameters only: validation rules, in the same form as <see cref="FieldModel.Rules"/>.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitEmptyCollections)]
    public List<string> Rules { get; init; } = new();
}
