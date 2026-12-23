using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Spec;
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
            : Resolve(references.Select(r => new PackSpec(r.Source, r.Sha256, r.Options)).ToList(), root, root, PackLock.Load(root));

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
            var lockSource = PackSources.IsUrl(pack.Source) ? pack.Source : FolderSource(pack.Source, baseDirectory, root);
            var (resolved, problems) = PackSources.Resolve(pack.Source, baseDirectory, lockSource, pack.Sha256, existingLock);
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
                Source = PackSources.IsUrl(p.Source) ? p.Source : FolderSource(p.Source, specDirectory, root),
                Sha256 = p.Sha256,
                Options = p.Options is { Count: > 0 } options ? new Dictionary<string, string>(options, StringComparer.Ordinal) : null,
            }).ToList();

    /// <summary>The model's packs as a spec in <paramref name="specDirectory"/> writes them (for <c>spec export</c>).</summary>
    public static IReadOnlyList<PackSpec> ForSpec(List<PackReference>? packs, string root, string specDirectory) =>
        packs is not { Count: > 0 }
            ? Array.Empty<PackSpec>()
            : packs.Select(p => new PackSpec(
                PackSources.IsUrl(p.Source) ? p.Source : FolderSource(p.Source, root, specDirectory),
                p.Sha256,
                p.Options)).ToList();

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
