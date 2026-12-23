using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;

namespace ArchitectLuna.PackSources.Sources;

/// <summary>
/// A zipped pack in Azure Blob Storage: <c>azblob://account/container/path/acme-saga-1.2.0.zip</c>.
/// Sign-in, in order: <c>AZURE_STORAGE_CONNECTION_STRING</c> when it is for that account;
/// <c>AZURE_STORAGE_SAS_TOKEN</c>; Azure's default credential chain (environment service principal,
/// workload identity, managed identity, Azure CLI, Azure Developer CLI, Visual Studio); with none, a
/// public container is read anonymously. <c>ARCHITECT_LUNA_AZURE_BLOB_ENDPOINT</c> points at another
/// endpoint (an emulator such as Azurite: <c>http://127.0.0.1:10000/devstoreaccount1</c>).
/// </summary>
public sealed class AzureBlobPackSource : IPackSource
{
    public const string EndpointVariable = "ARCHITECT_LUNA_AZURE_BLOB_ENDPOINT";

    public string Name => "azblob";

    public IReadOnlyCollection<string> Settings { get; } = new[] { "sha256" };

    public bool Handles(string source) => PackSourceRegistry.SchemeOf(source) == "azblob";

    public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken)
    {
        var parts = Uri.TryCreate(request.Source, UriKind.Absolute, out var uri)
            ? uri.AbsolutePath.Trim('/').Split('/', 2)
            : Array.Empty<string>();
        if (uri is null || uri.Host.Length == 0 || parts.Length < 2 || parts[0].Length == 0 || parts[1].Length == 0)
        {
            return new PackFetch.Failed("an Azure Blob source is azblob://account/container/blob, e.g. azblob://acmepacks/packs/acme-saga-1.2.0.zip.");
        }

        var account = uri.Host;
        var container = parts[0];
        var blobName = Uri.UnescapeDataString(parts[1]);
        var endpoint = Environment.GetEnvironmentVariable(EndpointVariable) is { Length: > 0 } custom
            ? new Uri(custom.TrimEnd('/') + "/")
            : new Uri($"https://{account}.blob.core.windows.net/");
        var blobUri = new Uri(endpoint, $"{container}/{Uri.EscapeDataString(blobName).Replace("%2F", "/", StringComparison.Ordinal)}");

        var attempts = new List<(string How, Func<BlobClient> Client)>();
        if (Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING") is { Length: > 0 } connection)
        {
            var service = new BlobServiceClient(connection);
            if (string.Equals(service.AccountName, account, StringComparison.OrdinalIgnoreCase))
            {
                attempts.Add(("AZURE_STORAGE_CONNECTION_STRING", () => service.GetBlobContainerClient(container).GetBlobClient(blobName)));
            }
        }

        if (Environment.GetEnvironmentVariable("AZURE_STORAGE_SAS_TOKEN") is { Length: > 0 } sas)
        {
            attempts.Add(("AZURE_STORAGE_SAS_TOKEN", () => new BlobClient(blobUri, new AzureSasCredential(sas.TrimStart('?')))));
        }

        // Azure sign-in tokens go only over https (an http endpoint is an emulator).
        if (attempts.Count == 0 && endpoint.Scheme == Uri.UriSchemeHttps)
        {
            attempts.Add(("Azure sign-in", () => new BlobClient(blobUri, new DefaultAzureCredential(new DefaultAzureCredentialOptions { ExcludeInteractiveBrowserCredential = true }))));
        }

        attempts.Add(("no sign-in", () => new BlobClient(blobUri)));

        var problems = new List<string>();
        foreach (var (how, client) in attempts)
        {
            try
            {
                var download = client().DownloadContent(cancellationToken);
                if (download.Value.Details.ContentLength > Download.MaxBytes)
                {
                    return new PackFetch.Failed(Download.TooBig);
                }

                return new PackFetch.Archive(download.Value.Content.ToArray());
            }
            catch (AuthenticationFailedException ex)
            {
                problems.Add($"{how}: {FirstLine(ex.Message)}");
            }
            catch (RequestFailedException ex) when (ex.Status is 401 or 403 || (ex.Status == 404 && how == "no sign-in"))
            {
                // Not allowed with this sign-in (a private container answers 404 to no sign-in): try the next.
                problems.Add($"{how}: {ex.Status} {ex.ErrorCode}");
            }
            catch (RequestFailedException ex)
            {
                return new PackFetch.Failed(ex.Status == 404
                    ? $"{account}/{container}/{blobName} was not found in Azure Blob Storage."
                    : $"could not be read from Azure Blob Storage: {ex.Status} {ex.ErrorCode}.");
            }
        }

        return new PackFetch.Failed($"could not be read from Azure Blob Storage ({string.Join("; ", problems)}). Sign in with 'az login', a managed identity or a service principal (AZURE_CLIENT_ID and friends), or set AZURE_STORAGE_SAS_TOKEN.");
    }

    private static string FirstLine(string text) => text.Split('\n', 2)[0].Trim();
}
