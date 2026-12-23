namespace ArchitectLuna.Core.Generation;

/// <summary>
/// One rendered output file. <see cref="RelativePath"/> is relative to the solution root.
/// </summary>
public sealed record GeneratedFile(string RelativePath, string Content)
{
    /// <summary>The packs that shaped this file (a template they replaced, a hook they filled, or a file they added). Empty for built-in output.</summary>
    public IReadOnlyList<string> Packs { get; init; } = Array.Empty<string>();

    /// <summary>Written only when the file doesn't exist yet; after that it is the team's (a pack's <c>ownership: once</c>).</summary>
    public bool WriteOnce { get; init; }
}
