namespace ArchitectLuna.Core.Spec;

/// <summary>
/// One spec option: the values it accepts, the value used when the spec omits it, and values that
/// used to be accepted with the message explaining what replaced them.
/// </summary>
public sealed record SpecOption(IReadOnlyList<string> Allowed, string Default, IReadOnlyDictionary<string, string>? Retired = null);

/// <summary>
/// The allowed values and defaults for every scaffold option a spec can set. Options whose
/// values name concrete adapters, persistence providers, target frameworks or solution file
/// formats are supplied by the CLI (which owns those registries), so Core stays free of
/// framework names (AGENTS.md invariant 2). The options Core owns — architecture, API style and
/// database apply mode — have fixed vocabularies here.
/// </summary>
public sealed record SpecVocabulary(
    SpecOption Adapter,
    SpecOption Persistence,
    SpecOption Framework,
    SpecOption SolutionFormat)
{
    public static readonly SpecOption Architecture = new(new[] { "clean-architecture", "vertical-slice" }, "clean-architecture");

    public static readonly SpecOption ApiStyle = new(new[] { "minimal-api", "controllers" }, "minimal-api");

    public static readonly SpecOption DatabaseApplyMode = new(Model.DatabaseApplyModeParser.KnownValues, "manual");

    public static readonly IReadOnlyList<string> CommandKinds = new[] { "create", "update", "delete", "action" };
}
