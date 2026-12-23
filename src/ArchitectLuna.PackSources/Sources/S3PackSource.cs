using Amazon;
using Amazon.Runtime;
using Amazon.Runtime.Credentials;
using Amazon.S3;
using Amazon.S3.Model;

namespace ArchitectLuna.PackSources.Sources;

/// <summary>
/// A zipped pack in Amazon S3 (or any S3-compatible store): <c>s3://bucket/path/acme-saga-1.2.0.zip</c>.
/// Sign-in is the AWS SDK's default chain: environment variables, the shared config and credentials
/// files (profiles, SSO), and the machine's role (EC2, ECS, EKS); with none, a public bucket is read
/// anonymously. The region comes from <c>AWS_REGION</c> or the profile (default us-east-1). For an
/// S3-compatible store (MinIO, a local emulator) set <c>AWS_ENDPOINT_URL_S3</c> or <c>AWS_ENDPOINT_URL</c>.
/// </summary>
public sealed class S3PackSource : IPackSource
{
    public string Name => "s3";

    public IReadOnlyCollection<string> Settings { get; } = new[] { "sha256" };

    public bool Handles(string source) => PackSourceRegistry.SchemeOf(source) == "s3";

    public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken) =>
        FetchAsync(request, cancellationToken).GetAwaiter().GetResult();

    private static async Task<PackFetch> FetchAsync(PackSourceRequest request, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(request.Source, UriKind.Absolute, out var uri) || uri.Host.Length == 0 || uri.AbsolutePath.Trim('/').Length == 0)
        {
            return new PackFetch.Failed("an S3 source is s3://bucket/key, e.g. s3://acme-packs/saga/acme-saga-1.2.0.zip.");
        }

        var bucket = uri.Host;
        var key = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        var config = new AmazonS3Config();
        var endpoint = Environment.GetEnvironmentVariable("AWS_ENDPOINT_URL_S3") is { Length: > 0 } s3Endpoint ? s3Endpoint
            : Environment.GetEnvironmentVariable("AWS_ENDPOINT_URL") is { Length: > 0 } anyEndpoint ? anyEndpoint
            : null;
        if (endpoint is not null)
        {
            // S3-compatible stores are addressed by path (host/bucket/key), not by bucket host name.
            config.ServiceURL = endpoint;
            config.ForcePathStyle = true;
            config.AuthenticationRegion = Region() ?? "us-east-1";
        }
        else
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(Region() ?? "us-east-1");
        }

        var credentials = Credentials();
        try
        {
            using var client = new AmazonS3Client(credentials, config);
            using var response = await client.GetObjectAsync(new GetObjectRequest { BucketName = bucket, Key = key }, cancellationToken);
            if (response.ContentLength > Download.MaxBytes)
            {
                return new PackFetch.Failed(Download.TooBig);
            }

            return Download.Read(response.ResponseStream) is { } bytes ? new PackFetch.Archive(bytes) : new PackFetch.Failed(Download.TooBig);
        }
        catch (AmazonS3Exception ex)
        {
            var hint = ex.StatusCode is System.Net.HttpStatusCode.Forbidden && credentials is AnonymousAWSCredentials
                ? " No AWS sign-in was found: set AWS_PROFILE or AWS_ACCESS_KEY_ID and AWS_SECRET_ACCESS_KEY, or run where an AWS role applies."
                : ex.StatusCode is System.Net.HttpStatusCode.MovedPermanently ? " The bucket is in another region: set AWS_REGION to it." : string.Empty;
            return new PackFetch.Failed($"could not be read from S3 ({bucket}/{key}): {ex.Message}{hint}");
        }
        catch (AmazonServiceException ex)
        {
            return new PackFetch.Failed($"could not be read from S3 ({bucket}/{key}): {ex.Message}");
        }
        catch (AmazonClientException ex)
        {
            return new PackFetch.Failed($"could not reach S3 for {bucket}/{key}: {ex.Message}");
        }
    }

    private static string? Region() =>
        Environment.GetEnvironmentVariable("AWS_REGION") is { Length: > 0 } region ? region
        : Environment.GetEnvironmentVariable("AWS_DEFAULT_REGION") is { Length: > 0 } fallback ? fallback
        : FallbackRegionFactory.GetRegionEndpoint()?.SystemName;

    /// <summary>The default credential chain, or anonymous (a public bucket) when it finds nothing.</summary>
    private static AWSCredentials Credentials()
    {
        try
        {
            return DefaultAWSCredentialsIdentityResolver.GetCredentials();
        }
        catch (AmazonClientException)
        {
            return new AnonymousAWSCredentials();
        }
    }
}
