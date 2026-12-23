using ArchitectLuna.Core.Packs;

namespace ArchitectLuna.PackSources;

/// <summary>
/// The pack cache, outside every solution: <c>ARCHITECT_LUNA_PACK_CACHE</c>, or
/// <c>~/.architect-luna/packs</c>. Each store keeps its own folder (<c>https</c>, <c>git</c>,
/// <c>nuget</c>, ...); a fetched pack is kept under its request and its checksum, so a pinned pack is
/// used offline and never fetched twice.
/// </summary>
public static class PackCache
{
    public static string Root =>
        Environment.GetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE") is { Length: > 0 } custom
            ? Path.GetFullPath(custom)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".architect-luna", "packs");

    /// <summary>The cache folder of one request (a store and a key such as an address), created on demand by callers.</summary>
    public static string For(string store, string key) =>
        Path.Combine(Root, store, PackHash.OfBytes(System.Text.Encoding.UTF8.GetBytes(key))[..16]);

    /// <summary>The unpacked pack folder cached for this archive hash in <paramref name="folder"/>, or null.</summary>
    public static string? Cached(string folder, string sha256)
    {
        var entry = Path.Combine(folder, sha256.ToLowerInvariant());
        var pointer = Path.Combine(entry, "pack-folder");
        if (!File.Exists(pointer))
        {
            return null;
        }

        var pack = Path.GetFullPath(Path.Combine(entry, File.ReadAllText(pointer).Trim()));
        return pack.StartsWith(entry, StringComparison.Ordinal) && Directory.Exists(pack) ? pack : null;
    }

    /// <summary>
    /// Unpacks <paramref name="bytes"/> (only <paramref name="subfolder"/>, when given) into the cache
    /// under its SHA-256 and returns the pack folder. Safe when two runs do it at once.
    /// </summary>
    public static (string? Folder, IReadOnlyList<string> Errors) Store(string folder, string sha256, byte[] bytes, string? subfolder)
    {
        if (Cached(folder, sha256) is { } cached)
        {
            return (cached, Array.Empty<string>());
        }

        var target = Path.Combine(folder, sha256.ToLowerInvariant());
        var staging = target + ".tmp-" + Guid.NewGuid().ToString("N")[..8];
        var (extracted, errors) = PackArchive.Extract(bytes, Path.Combine(staging, "pack"), subfolder);
        if (extracted is null)
        {
            TryDelete(staging);
            return (null, errors);
        }

        File.WriteAllText(Path.Combine(staging, "pack-folder"), Path.GetRelativePath(staging, extracted));
        try
        {
            Directory.CreateDirectory(folder);
            if (Directory.Exists(target))
            {
                // An unfinished entry from an older run: replace it.
                TryDelete(target);
            }

            Directory.Move(staging, target);
        }
        catch (IOException)
        {
            // Another run cached the same file first: use that one.
            TryDelete(staging);
        }

        var stored = Cached(folder, sha256);
        return stored is null
            ? (null, new[] { $"it could not be stored in the pack cache at {folder}." })
            : (stored, Array.Empty<string>());
    }

    public static void TryDelete(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
