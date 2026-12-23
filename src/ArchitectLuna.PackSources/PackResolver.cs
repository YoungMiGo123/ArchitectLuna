using ArchitectLuna.Core.Packs;

namespace ArchitectLuna.PackSources;

/// <summary>
/// Turns one spec entry into a loaded pack and its lock entry, the same way for every store
/// (docs/plans/023-pack-sources.md): pick the source by the address, check the spec keys it takes,
/// use the lock's exact pin (and the cache, offline) when the lock has this request, otherwise fetch;
/// check a downloaded file against the spec's <c>sha256</c> or the lock's; unpack it into the cache;
/// load and check the pack.
/// </summary>
public static class PackResolver
{
    /// <summary>A pack ready to use, and its lock entry.</summary>
    public sealed record Resolved(LoadedPack Pack, PackLockEntry Lock);

    /// <summary>
    /// Loads one pack. <paramref name="request"/> carries the spec's values (folders relative to its
    /// <see cref="PackSourceRequest.BaseDirectory"/>); <paramref name="lockKey"/> is how the lock
    /// records the request (folders relative to the solution root), and finds this request in
    /// <paramref name="existingLock"/>.
    /// </summary>
    public static (Resolved? Pack, IReadOnlyList<string> Errors) Resolve(
        PackSourceRequest request,
        PackLockEntry lockKey,
        PackLock? existingLock,
        PackSourceRegistry? registry = null,
        CancellationToken cancellationToken = default)
    {
        registry ??= PackSourceRegistry.Default;
        var label = $"pack '{request.Source}'";
        var source = registry.Find(request.Source);
        if (source is null)
        {
            return (null, new[] { $"{label}: no pack source reads '{Scheme(request.Source)}' addresses. Sources: {registry.Describe()}." });
        }

        var unsupported = new[] { "ref", "version", "feed", "sha256" }
            .Where(key => request.Setting(key) is not null && !source.Settings.Contains(key))
            .ToList();
        if (unsupported.Count > 0)
        {
            var takes = source.Settings.Count == 0 ? "only source, path and options" : $"{string.Join(", ", source.Settings)}, path and options";
            return (null, new[] { $"{label}: {string.Join(" and ", unsupported.Select(k => $"'{k}'"))} doesn't apply to {source.Name} packs, which take {takes}." });
        }

        var locked = existingLock?.Packs.FirstOrDefault(p => p.SameRequest(lockKey));
        var pinned = request.Sha256 ?? locked?.ArchiveSha256;
        var cacheFolder = PackCache.For(source.Name, CacheKey(lockKey));

        // A pinned download already in the cache: no network at all.
        if (pinned is not null && PackCache.Cached(cacheFolder, pinned) is { } cachedFolder)
        {
            var resolved = request.Sha256 is null || string.Equals(request.Sha256, locked?.ArchiveSha256, StringComparison.OrdinalIgnoreCase) ? locked?.Resolved : null;
            return Load(label, cachedFolder, lockKey with { Resolved = resolved, ArchiveSha256 = pinned.ToLowerInvariant() });
        }

        PackFetch fetch;
        try
        {
            fetch = source.Fetch(request with { Locked = locked }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            fetch = new PackFetch.Failed($"could not be fetched from {source.Name}: {ex.Message}");
        }

        switch (fetch)
        {
            case PackFetch.Failed failed:
                return (null, failed.Errors.Select(e => $"{label}: {e}").ToList());

            case PackFetch.Directory directory:
            {
                var folder = directory.Folder;
                if (!directory.PathApplied && !string.IsNullOrWhiteSpace(request.Path))
                {
                    var inner = Path.GetFullPath(Path.Combine(folder, request.Path));
                    var outer = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (!inner.StartsWith(outer, StringComparison.Ordinal) && inner != outer.TrimEnd(Path.DirectorySeparatorChar))
                    {
                        return (null, new[] { $"{label}: the path '{request.Path}' must be a folder inside it." });
                    }

                    if (!Directory.Exists(inner))
                    {
                        return (null, new[] { $"{label}: it has no folder '{request.Path}'." });
                    }

                    folder = inner;
                }

                return Load(label, folder, lockKey with { Resolved = fetch.Resolved });
            }

            case PackFetch.Archive archive:
            {
                var sha256 = PackHash.OfBytes(archive.Bytes);
                if (pinned is not null && !string.Equals(pinned, sha256, StringComparison.OrdinalIgnoreCase))
                {
                    var where = request.Sha256 is not null ? "the spec's sha256" : ".architect/packs.lock";
                    var fix = request.Sha256 is not null
                        ? "If the new file is the one you want, put its SHA-256 in the spec's sha256."
                        : "If the new file is the one you want, run 'architect-luna packs update' in the solution.";
                    return (null, new[] { $"{label}: the download's SHA-256 is {sha256}, but {where} expects {pinned}. Nothing was written. {fix}" });
                }

                var (stored, errors) = PackCache.Store(cacheFolder, sha256, archive.Bytes, string.IsNullOrWhiteSpace(request.Path) ? archive.DefaultPath : request.Path);
                return stored is null
                    ? (null, errors.Select(e => $"{label}: {e}").ToList())
                    : Load(label, stored, lockKey with { Resolved = fetch.Resolved, ArchiveSha256 = sha256 });
            }

            default:
                throw new InvalidOperationException($"Unknown pack fetch result {fetch.GetType().Name}.");
        }
    }

    private static (Resolved?, IReadOnlyList<string>) Load(string label, string folder, PackLockEntry entry)
    {
        var loaded = PackLoader.LoadFolder(folder);
        if (!loaded.Success)
        {
            return (null, loaded.Errors.Select(e => $"{label}: {e}").ToList());
        }

        var pack = loaded.Pack!;
        return (new Resolved(pack, entry with { Id = pack.Id, Version = pack.Manifest.Version.ToString(), ContentHash = pack.ContentHash }), Array.Empty<string>());
    }

    /// <summary>What identifies a request in the cache: the address alone when nothing else is set (so the cache of a plain URL stays put).</summary>
    private static string CacheKey(PackLockEntry key) =>
        key.Ref is null && key.PackageVersion is null && key.Feed is null && key.Path is null
            ? key.Source
            : string.Join('\n', key.Source, key.Ref, key.PackageVersion, key.Feed, key.Path);

    private static string Scheme(string source)
    {
        var colon = source.IndexOf(':');
        return colon > 0 ? source[..colon] : source;
    }
}
