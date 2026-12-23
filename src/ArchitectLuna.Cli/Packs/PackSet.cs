using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.PackSources;
using ArchitectLuna.Templates;

namespace ArchitectLuna.Cli.Packs;

/// <summary>
/// The packs one run uses (plan 020): loaded from their sources, layered into a
/// <see cref="TemplateCatalog"/>, with the lock entries that describe them (the built-in pack first).
/// </summary>
public sealed class PackSet
{
    private PackSet(TemplateCatalog catalog, IReadOnlyList<PackLockEntry> entries)
    {
        Catalog = catalog;
        Entries = entries;
    }

    /// <summary>No packs: only the built-in templates.</summary>
    public static PackSet None { get; } = new(TemplateCatalog.BuiltIn, new[] { BuiltInPack.LockEntry });

    public TemplateCatalog Catalog { get; }

    /// <summary>The lock entries of every pack in use, the built-in <c>dotnet-api</c> first.</summary>
    public IReadOnlyList<PackLockEntry> Entries { get; }

    public bool HasPacks => Catalog.HasPacks;

    public PackLock ToLock() => new() { Packs = Entries.ToList() };

    /// <summary>The packs a solution's model lists (sources relative to the solution root).</summary>
    public static (PackSet? Packs, IReadOnlyList<string> Errors) ForModel(ArchitectModel model, string root) =>
        model.Packs is not { Count: > 0 } references
            ? (None, Array.Empty<string>())
            : Resolve(references.Select(FromModel).ToList(), root, root, PackLock.Load(root));

    /// <summary>A model's pack reference as a spec entry (relative to the solution root).</summary>
    public static PackSpec FromModel(PackReference reference) =>
        new(reference.Source, reference.Sha256, reference.Options) { Ref = reference.Ref, Version = reference.Version, Feed = reference.Feed, Path = reference.Path };

    /// <summary>
    /// Loads each pack (folders relative to <paramref name="baseDirectory"/>, the spec's folder or the
    /// solution root) and layers them. Lock entries record folders relative to <paramref name="root"/>.
    /// </summary>
    public static (PackSet? Packs, IReadOnlyList<string> Errors) Resolve(IReadOnlyList<PackSpec> packs, string baseDirectory, string root, PackLock? existingLock)
    {
        if (packs.Count == 0)
        {
            return (None, Array.Empty<string>());
        }

        var errors = new List<string>();
        var layers = new List<PackLayer>();
        var entries = new List<PackLockEntry> { BuiltInPack.LockEntry };
        foreach (var pack in packs)
        {
            var request = new PackSourceRequest(pack.Source, baseDirectory, pack.Ref, pack.Version, pack.Feed, pack.Path, pack.Sha256);
            var lockKey = new PackLockEntry(string.Empty, string.Empty, Rebase(pack.Source, baseDirectory, root), string.Empty)
            {
                Ref = pack.Ref,
                PackageVersion = pack.Version,
                Feed = RebaseFeed(pack.Feed, baseDirectory, root),
                Path = pack.Path,
            };
            var (resolved, problems) = PackResolver.Resolve(request, lockKey, existingLock);
            errors.AddRange(problems);
            if (resolved is not null)
            {
                layers.Add(new PackLayer(resolved.Pack, pack.Options ?? new Dictionary<string, string>()));
                entries.Add(resolved.Lock);
            }
        }

        if (errors.Count > 0)
        {
            return (null, errors);
        }

        var (catalog, composeErrors) = TemplateCatalog.Compose(layers);
        return catalog is null ? (null, composeErrors) : (new PackSet(catalog, entries), Array.Empty<string>());
    }

    /// <summary>The spec's packs as the model keeps them: folder sources made relative to the solution root.</summary>
    public static List<PackReference>? ToModel(IReadOnlyList<PackSpec> packs, string specDirectory, string root) =>
        packs.Count == 0
            ? null
            : packs.Select(p => new PackReference
            {
                Source = Rebase(p.Source, specDirectory, root),
                Sha256 = p.Sha256,
                Options = p.Options is { Count: > 0 } options ? new Dictionary<string, string>(options, StringComparer.Ordinal) : null,
                Ref = p.Ref,
                Version = p.Version,
                Feed = RebaseFeed(p.Feed, specDirectory, root),
                Path = p.Path,
            }).ToList();

    /// <summary>The model's packs as a spec in <paramref name="specDirectory"/> writes them (for <c>spec export</c>).</summary>
    public static IReadOnlyList<PackSpec> ForSpec(List<PackReference>? packs, string root, string specDirectory) =>
        packs is not { Count: > 0 }
            ? Array.Empty<PackSpec>()
            : packs.Select(p => FromModel(p) with
            {
                Source = Rebase(p.Source, root, specDirectory),
                Feed = RebaseFeed(p.Feed, root, specDirectory),
            }).ToList();

    /// <summary>A source written relative to <paramref name="from"/>, relative to <paramref name="to"/>: folders move, addresses stay.</summary>
    private static string Rebase(string source, string from, string to) =>
        PackSourceRegistry.IsFolder(source) ? FolderSource(source, from, to) : source;

    /// <summary>A NuGet feed that is a folder moves like a folder source; an address or a nuget.config source name stays.</summary>
    private static string? RebaseFeed(string? feed, string from, string to) =>
        feed is not null && PackSourceRegistry.IsFolder(feed) && (Path.IsPathRooted(feed) || feed.StartsWith('.') || feed.Contains('/') || feed.Contains('\\'))
            ? FolderSource(feed, from, to)
            : feed;

    /// <summary>
    /// A folder source written relative to <paramref name="from"/>, rewritten relative to <paramref name="to"/>.
    /// An absolute path stays absolute, as the person wrote it.
    /// </summary>
    private static string FolderSource(string source, string from, string to) =>
        Path.IsPathRooted(source) ? source.Replace('\\', '/') : RelativeTo(to, Path.Combine(from, source));

    /// <summary><paramref name="path"/> relative to <paramref name="directory"/> with forward slashes (absolute when on another drive).</summary>
    private static string RelativeTo(string directory, string path)
    {
        var full = Path.GetFullPath(path);
        var relative = Path.GetRelativePath(Path.GetFullPath(directory), full);
        return (Path.IsPathRooted(relative) ? full : relative).Replace('\\', '/');
    }
}
