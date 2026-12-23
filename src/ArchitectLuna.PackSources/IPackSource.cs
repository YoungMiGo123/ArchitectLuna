using ArchitectLuna.Core.Packs;

namespace ArchitectLuna.PackSources;

/// <summary>
/// One kind of store packs come from (docs/plans/023-pack-sources.md): a folder, a web address, a git
/// repository, a NuGet feed, S3, Azure Blob Storage. The spec entry's <c>source</c> picks the store,
/// usually by its scheme. A source only fetches: checking, caching, extracting and pinning are done
/// the same way for every store by <see cref="PackResolver"/>, so a new store is one class registered
/// in <see cref="PackSourceRegistry"/>.
/// </summary>
/// <remarks>
/// Sign-in never comes from the spec. A source uses its store's own credential chain (git's
/// credential helpers, nuget.config, the AWS and Azure default credentials) or an environment
/// variable, so a spec can be committed and shared.
/// </remarks>
public interface IPackSource
{
    /// <summary>Short name used in messages and as the cache folder: <c>git</c>, <c>nuget</c>, ...</summary>
    string Name { get; }

    /// <summary>The spec keys this source reads, beyond <c>source</c>, <c>options</c> and <c>path</c> (which every source takes): e.g. <c>ref</c>, <c>sha256</c>.</summary>
    IReadOnlyCollection<string> Settings { get; }

    /// <summary>True when <paramref name="source"/> is an address this store serves (by its scheme).</summary>
    bool Handles(string source);

    /// <summary>
    /// Fetches the pack. When <see cref="PackSourceRequest.Locked"/> is set, fetch exactly what it
    /// resolved to (the same commit, the same package version), so a run repeats the last one.
    /// </summary>
    PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// What a spec entry asks for, as a source sees it. <see cref="BaseDirectory"/> is the spec's folder
/// (or the solution root), for relative folders. <see cref="Locked"/> is the lock entry for this same
/// request, if there is one.
/// </summary>
public sealed record PackSourceRequest(
    string Source,
    string BaseDirectory,
    string? Ref = null,
    string? Version = null,
    string? Feed = null,
    string? Path = null,
    string? Sha256 = null,
    PackLockEntry? Locked = null)
{
    /// <summary>The value of a spec key this request carries (ref, version, feed, path, sha256), or null.</summary>
    public string? Setting(string key) => key switch
    {
        "ref" => Ref,
        "version" => Version,
        "feed" => Feed,
        "path" => Path,
        "sha256" => Sha256,
        _ => null,
    };
}

/// <summary>What a source gives back.</summary>
public abstract record PackFetch
{
    /// <summary>The exact thing fetched (a commit, a package version), recorded in the lock; null when the checksum says it all.</summary>
    public string? Resolved { get; init; }

    /// <summary>A file to check, cache and unpack: a zip, tar or tar.gz (a NuGet package is a zip).</summary>
    /// <param name="Bytes">The file.</param>
    /// <param name="DefaultPath">The folder the pack lives in when the spec gives no <c>path</c> (a NuGet package keeps it in <c>architect-pack/</c>).</param>
    public sealed record Archive(byte[] Bytes, string? DefaultPath = null) : PackFetch;

    /// <summary>A folder on disk: a local pack (read fresh) or one the source cached itself (a git commit).</summary>
    /// <param name="Folder">The folder fetched; the request's <c>path</c> is applied to it unless <paramref name="PathApplied"/>.</param>
    /// <param name="PathApplied">True when <paramref name="Folder"/> already is the request's <c>path</c> (the source fetched only that).</param>
    public sealed record Directory(string Folder, bool PathApplied = false) : PackFetch;

    /// <summary>It could not be fetched; each message says why and, when it can, what to do.</summary>
    public sealed record Failed(IReadOnlyList<string> Errors) : PackFetch
    {
        public Failed(string error)
            : this(new[] { error })
        {
        }
    }
}
