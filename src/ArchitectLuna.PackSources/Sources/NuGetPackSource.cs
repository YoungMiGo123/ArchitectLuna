using NuGet.Common;
using NuGet.Configuration;
using NuGet.Credentials;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;
using NuGet.Versioning;

namespace ArchitectLuna.PackSources.Sources;

/// <summary>
/// A pack in a NuGet package on any feed: <c>nuget:Acme.Packs.Saga</c> with <c>version</c> (exact, or a
/// range such as <c>1.*</c>) and <c>feed</c> (an address, the name of a source in nuget.config, or a
/// folder; default nuget.org). The pack is the package's <c>architect-pack/</c> folder
/// (<c>architect-luna packs pack --format nupkg</c> writes it there). The lock records the exact version
/// and the package's SHA-256. Sign-in is NuGet's own: <c>packageSourceCredentials</c> in nuget.config
/// (which may read environment variables), <c>NuGetPackageSourceCredentials_&lt;name&gt;</c>, or a
/// credential provider such as Azure Artifacts'.
/// </summary>
public sealed class NuGetPackSource : IPackSource
{
    public const string Scheme = "nuget";

    /// <summary>Where a pack lives inside its package.</summary>
    public const string PackFolder = "architect-pack";

    public const string NuGetOrg = "https://api.nuget.org/v3/index.json";

    private static readonly Lazy<bool> CredentialService = new(() =>
    {
        DefaultCredentialServiceUtility.SetupDefaultCredentialService(NullLogger.Instance, nonInteractive: true);
        return true;
    });

    public string Name => "nuget";

    public IReadOnlyCollection<string> Settings { get; } = new[] { "version", "feed", "sha256" };

    public bool Handles(string source) => PackSourceRegistry.SchemeOf(source) == Scheme;

    public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken) =>
        FetchAsync(request, cancellationToken).GetAwaiter().GetResult();

    private static async Task<PackFetch> FetchAsync(PackSourceRequest request, CancellationToken cancellationToken)
    {
        var id = request.Source[(Scheme.Length + 1)..].Trim().TrimStart('/');
        if (id.Length == 0 || id.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_')))
        {
            return new PackFetch.Failed("a NuGet source is nuget:<package id>, e.g. nuget:Acme.Packs.Saga, with the version in 'version'.");
        }

        VersionRange range;
        if (request.Locked?.Resolved is { } locked && NuGetVersion.TryParse(locked, out var lockedVersion))
        {
            range = new VersionRange(lockedVersion, true, lockedVersion, true);
        }
        else if (request.Version is null)
        {
            range = VersionRange.Parse("*");
        }
        else if (NuGetVersion.TryParse(request.Version, out var exact))
        {
            range = new VersionRange(exact, true, exact, true);
        }
        else if (VersionRange.TryParse(request.Version, allowFloating: true, out var parsed) && parsed is not null)
        {
            range = parsed;
        }
        else
        {
            return new PackFetch.Failed($"'{request.Version}' is not a NuGet version or range (1.2.0, 1.*, [1.0,2.0)).");
        }

        var settings = NuGet.Configuration.Settings.LoadDefaultSettings(request.BaseDirectory);
        var feed = Feed(request.Feed, settings, request.BaseDirectory);
        if (feed.IsHttp)
        {
            _ = CredentialService.Value;
        }

        var repository = Repository.Factory.GetCoreV3(feed);
        using var cache = new SourceCacheContext { NoCache = true, DirectDownload = true };
        var logger = NullLogger.Instance;
        try
        {
            if (await repository.GetResourceAsync<FindPackageByIdResource>(cancellationToken) is not { } finder)
            {
                return new PackFetch.Failed($"{feed.Source} is not a NuGet feed this tool can read.");
            }

            var versions = (await finder.GetAllVersionsAsync(id, cache, logger, cancellationToken)).ToList();
            if (versions.Count == 0)
            {
                return new PackFetch.Failed($"the feed {feed.Source} has no package {id}{SignInHint(feed)}");
            }

            var version = range.FindBestMatch(versions);
            if (version is null)
            {
                return new PackFetch.Failed($"the feed {feed.Source} has no {id} version that fits '{request.Version}'. It has: {string.Join(", ", versions.OrderByDescending(v => v).Take(10))}.");
            }

            using var stream = new MemoryStream();
            if (!await finder.CopyNupkgToStreamAsync(id, version, stream, cache, logger, cancellationToken))
            {
                return new PackFetch.Failed($"{id} {version} could not be downloaded from {feed.Source}.");
            }

            if (stream.Length > Download.MaxBytes)
            {
                return new PackFetch.Failed(Download.TooBig);
            }

            return new PackFetch.Archive(stream.ToArray(), PackFolder) { Resolved = version.ToNormalizedString() };
        }
        catch (FatalProtocolException ex)
        {
            return new PackFetch.Failed($"the feed {feed.Source} could not be read: {Innermost(ex)}{SignInHint(feed)}");
        }
    }

    /// <summary>The feed: a nuget.config source by name or address (with its credentials), an address, or a folder.</summary>
    private static PackageSource Feed(string? feed, ISettings settings, string baseDirectory)
    {
        var configured = new PackageSourceProvider(settings).LoadPackageSources().ToList();
        if (feed is null)
        {
            return configured.FirstOrDefault(s => string.Equals(s.Source, NuGetOrg, StringComparison.OrdinalIgnoreCase))
                ?? new PackageSource(NuGetOrg, "nuget.org");
        }

        if (configured.FirstOrDefault(s => string.Equals(s.Name, feed, StringComparison.OrdinalIgnoreCase)
                || string.Equals(s.Source.TrimEnd('/'), feed.TrimEnd('/'), StringComparison.OrdinalIgnoreCase)) is { } match)
        {
            return match;
        }

        return PackSourceRegistry.HasScheme(feed)
            ? new PackageSource(feed)
            : new PackageSource(Path.GetFullPath(Path.Combine(baseDirectory, feed)));
    }

    private static string SignInHint(PackageSource feed) =>
        feed.IsHttp && feed.Credentials is null
            ? ". If the feed needs a sign-in, add it to nuget.config (packageSourceCredentials) or use its credential provider."
            : ".";

    private static string Innermost(Exception ex)
    {
        while (ex.InnerException is not null)
        {
            ex = ex.InnerException;
        }

        return ex.Message.TrimEnd('.');
    }
}
