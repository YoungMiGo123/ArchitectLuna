using System.Net;
using ArchitectLuna.Core.Packs;

namespace ArchitectLuna.Cli.Packs;

/// <summary>
/// Where packs come from (plan 020, decisions 8 and 9): a local folder, read fresh every run so a
/// team can edit, apply and build with no publish step; or an https address of a zipped pack,
/// downloaded once into a cache outside the solution and used from there afterwards, offline too.
/// </summary>
public static class PackSources
{
    /// <summary>Largest download accepted: a pack is templates and settings.</summary>
    private const long MaxDownloadBytes = PackLoader.MaxBytes;

    private static readonly Lazy<HttpClient> Http = new(() => new HttpClient { Timeout = TimeSpan.FromSeconds(60) });

    /// <summary>A pack ready to use, and its lock entry.</summary>
    public sealed record Resolved(LoadedPack Pack, PackLockEntry Lock);

    /// <summary>Anything with a scheme (<c>https://</c>, <c>http://</c>, <c>ftp://</c>, ...) is an address, never a folder; only https is downloaded.</summary>
    public static bool IsUrl(string source) => source.Contains("://", StringComparison.Ordinal);

    /// <summary>The pack cache: <c>ARCHITECT_LUNA_PACK_CACHE</c>, or <c>~/.architect-luna/packs</c>.</summary>
    public static string CacheRoot =>
        Environment.GetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE") is { Length: > 0 } custom
            ? Path.GetFullPath(custom)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".architect-luna", "packs");

    /// <summary>
    /// Loads one pack. <paramref name="source"/> is a folder (relative to <paramref name="baseDirectory"/>)
    /// or a URL; <paramref name="lockSource"/> is how the lock records it. <paramref name="expectedSha256"/>
    /// (spec) or the lock's archive hash pin a URL's download; a different download is an error.
    /// </summary>
    public static (Resolved? Pack, IReadOnlyList<string> Errors) Resolve(string source, string baseDirectory, string lockSource, string? expectedSha256, PackLock? existingLock)
    {
        if (IsUrl(source))
        {
            return ResolveUrl(source, expectedSha256, existingLock);
        }

        var folder = Path.GetFullPath(Path.Combine(baseDirectory, source));
        var loaded = PackLoader.LoadFolder(folder);
        if (!loaded.Success)
        {
            return (null, loaded.Errors.Select(e => $"pack '{source}': {e}").ToList());
        }

        var pack = loaded.Pack!;
        return (new Resolved(pack, new PackLockEntry(pack.Id, pack.Manifest.Version.ToString(), lockSource, pack.ContentHash)), Array.Empty<string>());
    }

    private static (Resolved? Pack, IReadOnlyList<string> Errors) ResolveUrl(string url, string? expectedSha256, PackLock? existingLock)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && IsLoopback(uri))))
        {
            return (null, new[] { $"pack '{url}': only https addresses are allowed (plain http only for localhost, for testing)." });
        }

        // The lock pins what this address gave last time; the spec's sha256, if any, wins.
        var pinned = expectedSha256 ?? existingLock?.Packs.FirstOrDefault(p => p.Source == url)?.ArchiveSha256;
        var urlFolder = Path.Combine(CacheRoot, "url", PackHash.OfBytes(System.Text.Encoding.UTF8.GetBytes(url))[..16]);

        if (pinned is not null && Cached(urlFolder, pinned) is { } cached)
        {
            return Load(url, cached, pinned);
        }

        byte[] bytes;
        try
        {
            bytes = Download(uri);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or InvalidOperationException)
        {
            return (null, new[] { $"pack '{url}' could not be downloaded: {ex.Message}" });
        }

        var sha256 = PackHash.OfBytes(bytes);
        if (pinned is not null && !string.Equals(pinned, sha256, StringComparison.OrdinalIgnoreCase))
        {
            var fix = expectedSha256 is not null
                ? "If the new file is the one you want, put its SHA-256 in the spec's sha256."
                : "If the new file is the one you want, run 'architect-luna packs update' in the solution.";
            var where = expectedSha256 is not null ? "the spec's sha256" : ".architect/packs.lock";
            return (null, new[] { $"pack '{url}': the download's SHA-256 is {sha256}, but {where} expects {pinned}. Nothing was written. {fix}" });
        }

        var target = Path.Combine(urlFolder, sha256);
        if (Cached(urlFolder, sha256) is not { } folder)
        {
            var staging = target + ".tmp-" + Guid.NewGuid().ToString("N")[..8];
            var (extracted, errors) = PackArchive.Extract(bytes, Path.Combine(staging, "pack"));
            if (extracted is null)
            {
                TryDelete(staging);
                return (null, errors.Select(e => $"pack '{url}': {e}").ToList());
            }

            File.WriteAllBytes(Path.Combine(staging, "archive"), bytes);
            File.WriteAllText(Path.Combine(staging, "pack-folder"), Path.GetRelativePath(staging, extracted));
            try
            {
                Directory.CreateDirectory(urlFolder);
                Directory.Move(staging, target);
            }
            catch (IOException)
            {
                // Another run cached the same file first: use that one.
                TryDelete(staging);
            }

            folder = Cached(urlFolder, sha256) ?? throw new IOException($"pack '{url}' could not be stored in the cache at {urlFolder}.");
        }

        return Load(url, folder, sha256);
    }

    private static (Resolved?, IReadOnlyList<string>) Load(string url, string folder, string sha256)
    {
        var loaded = PackLoader.LoadFolder(folder);
        if (!loaded.Success)
        {
            return (null, loaded.Errors.Select(e => $"pack '{url}': {e}").ToList());
        }

        var pack = loaded.Pack!;
        return (new Resolved(pack, new PackLockEntry(pack.Id, pack.Manifest.Version.ToString(), url, pack.ContentHash) { ArchiveSha256 = sha256 }), Array.Empty<string>());
    }

    /// <summary>The extracted pack folder cached for this archive hash, or null.</summary>
    private static string? Cached(string urlFolder, string sha256)
    {
        var entry = Path.Combine(urlFolder, sha256.ToLowerInvariant());
        var pointer = Path.Combine(entry, "pack-folder");
        if (!File.Exists(pointer) || !File.Exists(Path.Combine(entry, "archive")))
        {
            return null;
        }

        var folder = Path.GetFullPath(Path.Combine(entry, File.ReadAllText(pointer).Trim()));
        return folder.StartsWith(entry, StringComparison.Ordinal) && Directory.Exists(folder) ? folder : null;
    }

    private static byte[] Download(Uri uri)
    {
        using var response = Http.Value.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead).GetAwaiter().GetResult();
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"the server answered {(int)response.StatusCode} {response.ReasonPhrase}.");
        }

        if (response.Content.Headers.ContentLength > MaxDownloadBytes)
        {
            throw new InvalidOperationException($"the file is larger than {MaxDownloadBytes / 1024 / 1024} MB, too big for a pack.");
        }

        using var stream = response.Content.ReadAsStream();
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxDownloadBytes)
            {
                throw new InvalidOperationException($"the file is larger than {MaxDownloadBytes / 1024 / 1024} MB, too big for a pack.");
            }
        }

        return buffer.ToArray();
    }

    private static bool IsLoopback(Uri uri) =>
        uri.IsLoopback || (IPAddress.TryParse(uri.Host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address));

    private static void TryDelete(string folder)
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
