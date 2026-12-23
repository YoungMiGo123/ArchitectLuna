using YamlDotNet.Serialization;

namespace ArchitectLuna.Core.Model;

/// <summary>
/// An entity's rule that two of its rows can't cover the same time (docs/plans/022-no-overlapping-periods.md):
/// the period from <see cref="From"/> to <see cref="To"/> of one row may not overlap another's, among rows
/// with the same <see cref="Per"/> value (or among all rows when it is null). Soft-deleted rows don't count.
/// </summary>
public sealed class NoOverlapModel
{
    /// <summary>The field the period starts at. Required (not nullable).</summary>
    public required string From { get; init; }

    /// <summary>The field the period ends at, of the same type. Nullable means an empty end is no end.</summary>
    public required string To { get; init; }

    /// <summary>The field that groups rows, such as MachineId: only rows with the same value can clash. Null for all rows.</summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public string? Per { get; init; }

    /// <summary>
    /// True when the end itself is taken, so a booking until the 5th and one from the 5th clash. False (the
    /// default) when a period runs up to its end but not including it, so back-to-back periods are fine.
    /// </summary>
    [YamlMember(DefaultValuesHandling = DefaultValuesHandling.OmitDefaults)]
    public bool EndTaken { get; init; }
}
