using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace ArchitectLuna.PackSources.Sources;

/// <summary>
/// A zipped pack (<c>.zip</c>, <c>.tar.gz</c>) at an https address: a web server, a release page, an
/// artifact repository. Plain http only on this machine (for testing). A private server gets a token
/// from the environment: <c>ARCHITECT_LUNA_PACK_TOKEN_&lt;HOST&gt;</c>, sent only to that host and only
/// over https (or to this machine).
/// </summary>
public sealed class HttpPackSource : IPackSource
{
    /// <summary>The prefix of the per-host token variable: <c>ARCHITECT_LUNA_PACK_TOKEN_PACKS_ACME_COM</c> for packs.acme.com.</summary>
    public const string TokenVariablePrefix = "ARCHITECT_LUNA_PACK_TOKEN_";

    private static readonly Lazy<HttpClient> Http = new(() => new HttpClient { Timeout = TimeSpan.FromSeconds(100) });

    public string Name => "https";

    public IReadOnlyCollection<string> Settings { get; } = new[] { "sha256" };

    public bool Handles(string source) => PackSourceRegistry.SchemeOf(source) is "https" or "http";

    public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(request.Source, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && IsLoopback(uri))))
        {
            return new PackFetch.Failed("only https addresses are allowed (plain http only for localhost, for testing).");
        }

        using var message = new HttpRequestMessage(HttpMethod.Get, uri);
        if (Token(uri.Host) is { } token)
        {
            message.Headers.Authorization = token.Contains(' ', StringComparison.Ordinal)
                ? AuthenticationHeaderValue.Parse(token)
                : new AuthenticationHeaderValue("Bearer", token);
        }

        try
        {
            using var response = Http.Value.Send(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var hint = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound && Token(uri.Host) is null
                    ? $" If the server needs a sign-in, put a token in {TokenVariable(uri.Host)}."
                    : string.Empty;
                return new PackFetch.Failed($"could not be downloaded: the server answered {(int)response.StatusCode} {response.ReasonPhrase}.{hint}");
            }

            if (response.Content.Headers.ContentLength > Download.MaxBytes)
            {
                return new PackFetch.Failed(Download.TooBig);
            }

            using var stream = response.Content.ReadAsStream(cancellationToken);
            return Download.Read(stream) is { } bytes ? new PackFetch.Archive(bytes) : new PackFetch.Failed(Download.TooBig);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            return new PackFetch.Failed($"could not be downloaded: {ex.Message}");
        }
    }

    /// <summary>The environment variable holding the token for <paramref name="host"/>: letters and digits upper-cased, anything else '_'.</summary>
    public static string TokenVariable(string host)
    {
        var name = new StringBuilder(TokenVariablePrefix);
        foreach (var c in host)
        {
            name.Append(char.IsAsciiLetterOrDigit(c) ? char.ToUpperInvariant(c) : '_');
        }

        return name.ToString();
    }

    private static string? Token(string host) =>
        Environment.GetEnvironmentVariable(TokenVariable(host)) is { Length: > 0 } token ? token.Trim() : null;

    private static bool IsLoopback(Uri uri) =>
        uri.IsLoopback || (IPAddress.TryParse(uri.Host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address));
}
