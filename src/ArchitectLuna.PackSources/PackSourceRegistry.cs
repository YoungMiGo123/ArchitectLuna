using System.Text.RegularExpressions;
using ArchitectLuna.PackSources.Sources;

namespace ArchitectLuna.PackSources;

/// <summary>
/// The stores packs can come from. <see cref="Default"/> has every built-in one; a new store is a class
/// implementing <see cref="IPackSource"/> added to the list (docs/packs.md, "Adding a pack source").
/// </summary>
public sealed partial class PackSourceRegistry
{
    private readonly IReadOnlyList<IPackSource> _sources;

    public PackSourceRegistry(IEnumerable<IPackSource> sources) => _sources = sources.ToList();

    /// <summary>Folder, https, git, NuGet, S3 and Azure Blob Storage.</summary>
    public static PackSourceRegistry Default { get; } = new(new IPackSource[]
    {
        new FolderPackSource(),
        new HttpPackSource(),
        new GitPackSource(),
        new NuGetPackSource(),
        new S3PackSource(),
        new AzureBlobPackSource(),
    });

    public IReadOnlyList<IPackSource> Sources => _sources;

    /// <summary>The source that reads <paramref name="source"/>, or null when none does.</summary>
    public IPackSource? Find(string source) => _sources.FirstOrDefault(s => s.Handles(source));

    /// <summary>True when <paramref name="source"/> is a local folder (it has no scheme): it is written relative to the spec or the solution.</summary>
    public static bool IsFolder(string source) => !HasScheme(source);

    /// <summary>True for <c>name:...</c> with a name of two or more letters (so <c>C:\packs</c> stays a folder).</summary>
    public static bool HasScheme(string source) => SchemePattern().IsMatch(source);

    /// <summary>The scheme in lower case (<c>git+https</c>), or null for a folder.</summary>
    public static string? SchemeOf(string source) =>
        SchemePattern().Match(source) is { Success: true } match ? match.Groups[1].Value.ToLowerInvariant() : null;

    public string Describe() => string.Join(", ", _sources.Select(s => s.Name));

    [GeneratedRegex("^([A-Za-z][A-Za-z0-9+.-]+):")]
    private static partial Regex SchemePattern();
}
