using System.Diagnostics;
using System.Net;
using System.Text;
using ArchitectLuna.Cli.Packs;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.PackSources;
using ArchitectLuna.PackSources.Sources;
using Xunit;

namespace ArchitectLuna.Template.Tests.Packs;

/// <summary>
/// Plan 023: packs from any store through one source layer. Folder, https, git and NuGet are proven
/// here against real local servers and repositories (a git repo on disk, a NuGet folder feed, a NuGet
/// v3 feed over http that needs a sign-in). S3 and Azure Blob run against emulators when the
/// environment points at one (<see cref="EmulatorFactAttribute"/>); the real public services
/// (github.com, nuget.org) when <c>LUNA_TEST_REAL_SERVICES=1</c>.
/// </summary>
[Collection(PackCacheCollection.Name)]
public sealed class PackSourceTests
{
    private const string PackYaml = """
        id: acme/rules
        version: 1.0.0
        templates:
          - id: acme/rules/notes
            path: notes.sbn
            output: docs/rules.md
        """;

    // ---------- choosing a source ----------

    [Theory]
    [InlineData("./packs/rules", "folder")]
    [InlineData("../packs/rules", "folder")]
    [InlineData("/shared/packs/rules", "folder")]
    [InlineData(@"C:\packs\rules", "folder")]
    [InlineData("https://packs.example.com/rules.zip", "https")]
    [InlineData("git+https://github.com/acme/packs.git", "git")]
    [InlineData("git+ssh://git@github.com/acme/packs.git", "git")]
    [InlineData("nuget:Acme.Packs.Rules", "nuget")]
    [InlineData("s3://acme-packs/rules.zip", "s3")]
    [InlineData("azblob://acmepacks/packs/rules.zip", "azblob")]
    public void TheAddressPicksTheStore(string source, string store) =>
        Assert.Equal(store, PackSourceRegistry.Default.Find(source)!.Name);

    [Fact]
    public void UnknownStores_AndSettingsAStoreDoesNotTake_AreErrors()
    {
        using var cache = new CacheFolder();
        var (none, unknown) = Resolve(new PackSourceRequest("svn://example.com/packs", "/"));
        Assert.Null(none);
        Assert.Contains("no pack source reads 'svn' addresses. Sources: folder, https, git, nuget, s3, azblob", Assert.Single(unknown));

        var (_, wrongKey) = Resolve(new PackSourceRequest("nuget:Acme.Rules", "/", Ref: "v1"));
        Assert.Contains("'ref' doesn't apply to nuget packs, which take version, feed, sha256, path and options", Assert.Single(wrongKey));

        var (_, folderSha) = Resolve(new PackSourceRequest("./rules", "/", Sha256: new string('a', 64)));
        Assert.Contains("'sha256' doesn't apply to folder packs", Assert.Single(folderSha));
    }

    [Fact]
    public void AnotherStore_IsOneClass()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("rules", PackYaml, ("notes.sbn", "# notes"));
        var bytes = PackArchive.Create(PackLoader.LoadFolder(folder).Pack!);
        var registry = new PackSourceRegistry(PackSourceRegistry.Default.Sources.Append(new MemoryStore(bytes)));

        var (pack, errors) = PackResolver.Resolve(new PackSourceRequest("mem:rules", "/"), Key("mem:rules"), null, registry);
        Assert.True(pack is not null, string.Join("\n", errors));
        Assert.Equal("acme/rules", pack!.Pack.Id);
        Assert.Equal("r1", pack.Lock.Resolved);
        Assert.Equal(PackHash.OfBytes(bytes), pack.Lock.ArchiveSha256);
    }

    // ---------- https ----------

    [Fact]
    public void Https_SendsTheHostsToken_FromTheEnvironment_AndSaysWhichVariableWhenRefused()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var archive = PackArchive.Create(PackLoader.LoadFolder(workspace.Pack("rules", PackYaml, ("notes.sbn", "# notes"))).Pack!);
        using var server = new TestServer(context =>
        {
            if (context.Request.Headers["Authorization"] != "Bearer s3cret")
            {
                context.Response.StatusCode = 401;
                return;
            }

            context.Response.OutputStream.Write(archive);
        });
        var url = server.Url + "rules.zip";
        var variable = HttpPackSource.TokenVariable("127.0.0.1");
        Assert.Equal("ARCHITECT_LUNA_PACK_TOKEN_127_0_0_1", variable);

        using (new EnvironmentVariable(variable, null))
        {
            var (none, errors) = Resolve(new PackSourceRequest(url, "/"));
            Assert.Null(none);
            Assert.Contains($"401", Assert.Single(errors));
            Assert.Contains($"put a token in {variable}", errors[0]);
        }

        using (new EnvironmentVariable(variable, "s3cret"))
        {
            var (pack, errors) = Resolve(new PackSourceRequest(url, "/"));
            Assert.True(pack is not null, string.Join("\n", errors));
            Assert.Equal(PackHash.OfBytes(archive), pack!.Lock.ArchiveSha256);
        }
    }

    [Fact]
    public void Path_PicksThePackFolderInsideABiggerArchive()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        workspace.Pack("repo/packs/rules", PackYaml, ("notes.sbn", "# notes"));
        File.WriteAllText(Path.Combine(workspace.Root, "repo", "README.md"), "not a pack");
        var archive = Zip(Path.Combine(workspace.Root, "repo"));
        using var server = new TestServer(context => context.Response.OutputStream.Write(archive));

        var (pack, errors) = Resolve(new PackSourceRequest(server.Url + "repo.zip", "/", Path: "packs/rules"));
        Assert.True(pack is not null, string.Join("\n", errors));
        Assert.Equal("acme/rules", pack!.Pack.Id);
        Assert.Equal("packs/rules", pack.Lock.Path);

        var (_, missing) = Resolve(new PackSourceRequest(server.Url + "repo.zip", "/", Path: "packs/other"));
        Assert.Contains("the archive has no folder 'packs/other'", Assert.Single(missing));
        var (_, outside) = Resolve(new PackSourceRequest(server.Url + "repo.zip", "/", Path: "../etc"));
        Assert.Contains("must be a folder inside the archive", Assert.Single(outside));
    }

    // ---------- git ----------

    [Fact]
    public void Git_ResolvesTheRefToACommit_PinsIt_AndWorksOfflineFromTheCache()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var repo = Path.Combine(workspace.Root, "packs-repo");
        workspace.Pack("packs-repo/packs/rules", PackYaml, ("notes.sbn", "# notes v1"));
        File.WriteAllText(Path.Combine(repo, "README.md"), "team packs");
        Git(repo, "init", "--quiet", "--initial-branch", "main");
        Git(repo, "add", ".");
        Git(repo, "commit", "--quiet", "-m", "first");
        Git(repo, "tag", "v1.0.0");
        var first = Git(repo, "rev-parse", "HEAD").Trim();

        var source = $"git+file://{repo}";
        var request = new PackSourceRequest(source, "/", Ref: "v1.0.0", Path: "packs/rules");
        var key = Key(source) with { Ref = "v1.0.0", Path = "packs/rules" };
        var (pack, errors) = PackResolver.Resolve(request, key, null);
        Assert.True(pack is not null, string.Join("\n", errors));
        Assert.Equal(first, pack!.Lock.Resolved);
        Assert.Equal("acme/rules", pack.Pack.Id);
        Assert.Equal("# notes v1", pack.Pack.Files["notes.sbn"]);
        var locked = new PackLock { Packs = { pack.Lock } };

        // The tag moves to a new commit: the lock keeps the old one; without the lock the new one is used.
        File.WriteAllText(Path.Combine(repo, "packs", "rules", "notes.sbn"), "# notes v2");
        Git(repo, "commit", "--quiet", "-am", "second");
        Git(repo, "tag", "--force", "v1.0.0");
        var second = Git(repo, "rev-parse", "HEAD").Trim();

        var (pinned, _) = PackResolver.Resolve(request, key, locked);
        Assert.Equal(first, pinned!.Lock.Resolved);
        Assert.Equal(pack.Pack.ContentHash, pinned.Lock.ContentHash);

        var (moved, _) = PackResolver.Resolve(request, key, null);
        Assert.Equal(second, moved!.Lock.Resolved);
        Assert.Equal("# notes v2", moved.Pack.Files["notes.sbn"]);

        // No ref: the default branch. A full commit as the ref works too.
        var (head, headErrors) = PackResolver.Resolve(request with { Ref = null }, key with { Ref = null }, null);
        Assert.True(head is not null, string.Join("\n", headErrors));
        Assert.Equal(second, head!.Lock.Resolved);
        var (byCommit, commitErrors) = PackResolver.Resolve(request with { Ref = first }, key with { Ref = first }, null);
        Assert.True(byCommit is not null, string.Join("\n", commitErrors));
        Assert.Equal("# notes v1", byCommit!.Pack.Files["notes.sbn"]);

        // The repository is gone: the locked commit comes from the cache.
        Directory.Delete(repo, recursive: true);
        var (offline, offlineErrors) = PackResolver.Resolve(request, key, locked);
        Assert.True(offline is not null, string.Join("\n", offlineErrors));
        Assert.Equal(first, offline!.Lock.Resolved);
    }

    [Fact]
    public void Git_ExplainsAMissingFolderAndAnUnreachableRepository()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var repo = Path.Combine(workspace.Root, "repo");
        workspace.Pack("repo/rules", PackYaml, ("notes.sbn", "# notes"));
        Git(repo, "init", "--quiet", "--initial-branch", "main");
        Git(repo, "add", ".");
        Git(repo, "commit", "--quiet", "-m", "first");

        var (_, noFolder) = Resolve(new PackSourceRequest($"git+file://{repo}", "/", Path: "packs/missing"));
        Assert.Contains("has no folder 'packs/missing'", Assert.Single(noFolder));

        var (_, noRepo) = Resolve(new PackSourceRequest($"git+file://{repo}-gone", "/"));
        Assert.Contains("could not be fetched with git", Assert.Single(noRepo));
        Assert.Contains("the spec never holds one", noRepo[0]);

        var (_, ext) = Resolve(new PackSourceRequest("git+ext::sh -c touch% /tmp/pwned", "/"));
        Assert.Contains("a git source is git+https://, git+ssh:// or git+file://", Assert.Single(ext));
    }

    // ---------- NuGet ----------

    [Fact]
    public void NuGet_FromAFolderFeed_ResolvesTheRange_PinsTheVersion_AndWorksOffline()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var feed = Path.Combine(workspace.Root, "feed");
        Directory.CreateDirectory(feed);
        foreach (var version in new[] { "1.0.0", "1.1.0", "2.0.0" })
        {
            WriteNupkg(workspace, feed, version);
        }

        var request = new PackSourceRequest("nuget:acme.rules", workspace.Root, Version: "1.*", Feed: "./feed");
        var key = Key("nuget:acme.rules") with { PackageVersion = "1.*", Feed = "./feed" };
        var (pack, errors) = PackResolver.Resolve(request, key, null);
        Assert.True(pack is not null, string.Join("\n", errors));
        Assert.Equal("1.1.0", pack!.Lock.Resolved);
        Assert.Equal("1.1.0", pack.Pack.Manifest.Version.ToString());
        Assert.NotNull(pack.Lock.ArchiveSha256);
        var locked = new PackLock { Packs = { pack.Lock } };

        // A newer 1.x arrives: the lock keeps 1.1.0; without it 1.2.0 is picked.
        WriteNupkg(workspace, feed, "1.2.0");
        Assert.Equal("1.1.0", PackResolver.Resolve(request, key, locked).Pack!.Lock.Resolved);
        Assert.Equal("1.2.0", PackResolver.Resolve(request, key, null).Pack!.Lock.Resolved);

        // An exact version is exact (not "1.0.0 or later").
        Assert.Equal("1.0.0", PackResolver.Resolve(request with { Version = "1.0.0" }, key with { PackageVersion = "1.0.0" }, null).Pack!.Lock.Resolved);

        var (_, noMatch) = PackResolver.Resolve(request with { Version = "[9.0,)" }, key with { PackageVersion = "[9.0,)" }, null);
        Assert.Contains("has no acme.rules version that fits '[9.0,)'. It has: 2.0.0, 1.2.0, 1.1.0, 1.0.0.", Assert.Single(noMatch));

        // The feed is gone: the locked package comes from the cache.
        Directory.Delete(feed, recursive: true);
        var (offline, offlineErrors) = PackResolver.Resolve(request, key, locked);
        Assert.True(offline is not null, string.Join("\n", offlineErrors));
        Assert.Equal("1.1.0", offline!.Lock.Resolved);
    }

    [Fact]
    public void NuGet_FromAPrivateV3Feed_UsesTheCredentialsInNuGetConfig()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var nupkg = WriteNupkg(workspace, workspace.Root, "1.0.0");
        var bytes = File.ReadAllBytes(nupkg);
        var expected = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("luna:feed-pass"));
        using var server = new TestServer(context =>
        {
            if (context.Request.Headers["Authorization"] != expected)
            {
                context.Response.StatusCode = 401;
                context.Response.AddHeader("WWW-Authenticate", "Basic realm=\"feed\"");
                return;
            }

            var path = context.Request.Url!.AbsolutePath;
            var body = path switch
            {
                "/v3/index.json" => Encoding.UTF8.GetBytes($$"""{"version":"3.0.0","resources":[{"@id":"{{context.Request.Url.GetLeftPart(UriPartial.Authority)}}/flat/","@type":"PackageBaseAddress/3.0.0"}]}"""),
                "/flat/acme.rules/index.json" => Encoding.UTF8.GetBytes("""{"versions":["1.0.0"]}"""),
                "/flat/acme.rules/1.0.0/acme.rules.1.0.0.nupkg" => bytes,
                _ => null,
            };
            if (body is null)
            {
                context.Response.StatusCode = 404;
                return;
            }

            context.Response.OutputStream.Write(body);
        });

        // The spec's folder has a nuget.config naming the feed; the password comes from the environment.
        var specFolder = Path.Combine(workspace.Root, "spec");
        Directory.CreateDirectory(specFolder);
        File.WriteAllText(Path.Combine(specFolder, "nuget.config"), $"""
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <add key="acme" value="{server.Url}v3/index.json" allowInsecureConnections="true" />
              </packageSources>
              <packageSourceCredentials>
                <acme>
                  <add key="Username" value="luna" />
                  <add key="ClearTextPassword" value="%LUNA_TEST_FEED_PASSWORD%" />
                </acme>
              </packageSourceCredentials>
            </configuration>
            """);

        var request = new PackSourceRequest("nuget:acme.rules", specFolder, Version: "1.0.0", Feed: "acme");
        using (new EnvironmentVariable("LUNA_TEST_FEED_PASSWORD", "feed-pass"))
        {
            var (pack, errors) = PackResolver.Resolve(request, Key("nuget:acme.rules") with { PackageVersion = "1.0.0", Feed = "acme" }, null);
            Assert.True(pack is not null, string.Join("\n", errors));
            Assert.Equal("1.0.0", pack!.Lock.Resolved);
            Assert.Equal(PackHash.OfBytes(bytes), pack.Lock.ArchiveSha256);
        }

        using (new EnvironmentVariable("LUNA_TEST_FEED_PASSWORD", "wrong"))
        {
            using var other = new CacheFolder();
            var (none, errors) = PackResolver.Resolve(request, Key("nuget:acme.rules") with { PackageVersion = "1.0.0", Feed = "acme" }, null);
            Assert.Null(none);
            Assert.Contains("could not be read", Assert.Single(errors));
        }
    }

    [Fact]
    public void PacksPack_WritesANupkg_WithThePackInItsOwnFolder()
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("rules", PackYaml, ("notes.sbn", "# notes"));
        var output = Path.Combine(workspace.Root, "dist");
        var result = PackOperations.Pack(folder, output, PackOperations.Format.Nupkg, null);
        Assert.Equal(0, result.ExitCode);
        Assert.Equal(Path.Combine(output, "acme.rules.1.0.0.nupkg"), result.ArchivePath);
        using var zip = System.IO.Compression.ZipFile.OpenRead(result.ArchivePath!);
        Assert.Contains(zip.Entries, e => e.FullName == "architect-pack/pack.yaml");
        Assert.Contains(zip.Entries, e => e.FullName == "architect-pack/notes.sbn");
        Assert.Contains(zip.Entries, e => e.FullName == "acme.rules.nuspec");

        var bad = PackOperations.Pack(folder, output, PackOperations.Format.Nupkg, "not a valid id");
        Assert.Contains("isn't a NuGet package id", Assert.Single(bad.Errors));
    }

    // ---------- the spec, the model and the lock ----------

    [Fact]
    public void TheSpecKeys_ReachTheModelAndTheLock_AndComeBackOutOfSpecExport()
    {
        const string yaml = """
            solution: Shop
            packs:
              - source: git+https://github.com/acme/packs.git
                ref: v1.4.0
                path: packs/saga
              - source: nuget:Acme.Packs.Audit
                version: 2.*
                feed: ../feeds/local
              - source: s3://acme-packs/house-rules-1.0.0.zip
                sha256: 0f355aee20b594127f19f20bd38e153fd4b008ae2e4b7b9120b5c4e580ddfab1
            features: []
            """;
        var spec = SpecLoader.Load(yaml, ArchitectLuna.Cli.Scaffolding.SpecApplier.Vocabulary);
        Assert.True(spec.Success, string.Join("\n", spec.Errors));
        var packs = spec.Spec!.Packs;
        Assert.Equal(("v1.4.0", "packs/saga"), (packs[0].Ref, packs[0].Path));
        Assert.Equal(("2.*", "../feeds/local"), (packs[1].Version, packs[1].Feed));

        // The model keeps them relative to the solution root (/work/Shop): the folder feed moves.
        var model = PackSet.ToModel(packs, "/work/specs", "/work/Shop")!;
        Assert.Equal("../feeds/local", model[1].Feed);
        Assert.Equal("v1.4.0", model[0].Ref);
        var back = PackSet.ForSpec(model, "/work/Shop", "/work/specs");
        Assert.Equal(packs.Select(p => (p.Source, p.Ref, p.Version, p.Feed, p.Path, p.Sha256)), back.Select(p => (p.Source, p.Ref, p.Version, p.Feed, p.Path, p.Sha256)));

        var written = SpecWriter.Write(spec.Spec with { Packs = back });
        Assert.Contains("    ref: v1.4.0\n    path: packs/saga\n", written.ReplaceLineEndings("\n"));
        Assert.Contains("    version: \"2.*\"\n    feed: \"../feeds/local\"\n", written.ReplaceLineEndings("\n"));
        var reread = SpecLoader.Load(written, ArchitectLuna.Cli.Scaffolding.SpecApplier.Vocabulary);
        Assert.True(reread.Success, string.Join("\n", reread.Errors));
        Assert.Equal(packs, reread.Spec!.Packs.Select(p => p with { Options = null }).ToList(), PackSpecFields.Instance);

        var typo = SpecLoader.Load(yaml.Replace("ref: v1.4.0", "reff: v1.4.0"), ArchitectLuna.Cli.Scaffolding.SpecApplier.Vocabulary);
        Assert.Contains("unknown key 'reff'. Allowed keys: source, sha256, options, ref, version, feed, path. Did you mean 'ref'?", Assert.Single(typo.Errors));
    }

    [Fact]
    public void TheLock_RecordsTheRequestAndWhatItResolvedTo_AndAMovedRefIsAChange()
    {
        var entry = new PackLockEntry("acme/saga", "1.4.0", "git+https://github.com/acme/packs.git", "sha256:aa") { Ref = "v1.4.0", Path = "packs/saga", Resolved = new string('b', 40) };
        var json = new PackLock { Packs = { entry } }.Serialize();
        Assert.Contains("\"ref\": \"v1.4.0\"", json);
        Assert.Contains("\"resolved\": \"" + new string('b', 40) + "\"", json);
        Assert.Contains("(ref v1.4.0, path packs/saga, got bbbbbbbbbbbb)", entry.Describe());

        var moved = PackChange.Compare(new PackLock { Packs = { entry } }, new[] { entry with { Resolved = new string('c', 40) } });
        Assert.Equal(PackChange.Changed, Assert.Single(moved).Kind);
        Assert.Empty(PackChange.Compare(new PackLock { Packs = { entry } }, new[] { entry }));
    }

    // ---------- emulators and real services ----------

    [EmulatorFact("LUNA_TEST_S3_ENDPOINT")]
    public async Task S3_ReadsAZippedPack_WithTheDefaultAwsCredentials()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var archive = PackArchive.Create(PackLoader.LoadFolder(workspace.Pack("rules", PackYaml, ("notes.sbn", "# notes"))).Pack!);
        var endpoint = Environment.GetEnvironmentVariable("LUNA_TEST_S3_ENDPOINT")!;
        using var endpointVariable = new EnvironmentVariable("AWS_ENDPOINT_URL_S3", endpoint);
        using var keyId = new EnvironmentVariable("AWS_ACCESS_KEY_ID", "luna");
        using var secret = new EnvironmentVariable("AWS_SECRET_ACCESS_KEY", "luna-secret");
        using var region = new EnvironmentVariable("AWS_REGION", "us-east-1");

        var bucket = "luna-packs-" + Guid.NewGuid().ToString("N")[..8];
        using (var client = new Amazon.S3.AmazonS3Client(new Amazon.S3.AmazonS3Config { ServiceURL = endpoint, ForcePathStyle = true, AuthenticationRegion = "us-east-1" }))
        {
            await client.PutBucketAsync(bucket);
            await client.PutObjectAsync(new Amazon.S3.Model.PutObjectRequest { BucketName = bucket, Key = "team/acme-rules-1.0.0.zip", InputStream = new MemoryStream(archive) });
        }

        var source = $"s3://{bucket}/team/acme-rules-1.0.0.zip";
        var (pack, errors) = Resolve(new PackSourceRequest(source, "/", Sha256: PackHash.OfBytes(archive)));
        Assert.True(pack is not null, string.Join("\n", errors));
        Assert.Equal("acme/rules", pack!.Pack.Id);
        Assert.Equal(PackHash.OfBytes(archive), pack.Lock.ArchiveSha256);

        var (_, missing) = Resolve(new PackSourceRequest($"s3://{bucket}/team/missing.zip", "/"));
        Assert.Contains("could not be read from S3", Assert.Single(missing));
    }

    [EmulatorFact("LUNA_TEST_AZURITE")]
    public void AzureBlob_ReadsAZippedPack_WithAConnectionStringOrASasToken_AndNotWithout()
    {
        using var cache = new CacheFolder();
        using var workspace = new PackWorkspace();
        var archive = PackArchive.Create(PackLoader.LoadFolder(workspace.Pack("rules", PackYaml, ("notes.sbn", "# notes"))).Pack!);
        var connection = Environment.GetEnvironmentVariable("LUNA_TEST_AZURITE")!;
        var service = new Azure.Storage.Blobs.BlobServiceClient(connection);
        var container = service.GetBlobContainerClient("packs-" + Guid.NewGuid().ToString("N")[..8]);
        container.Create();
        var blob = container.GetBlobClient("team/acme-rules-1.0.0.zip");
        blob.Upload(new BinaryData(archive));

        var source = $"azblob://{service.AccountName}/{container.Name}/team/acme-rules-1.0.0.zip";
        var endpoint = service.Uri.ToString();
        using var endpointVariable = new EnvironmentVariable(AzureBlobPackSource.EndpointVariable, endpoint);

        using (new EnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING", connection))
        {
            var (pack, errors) = Resolve(new PackSourceRequest(source, "/"));
            Assert.True(pack is not null, string.Join("\n", errors));
            Assert.Equal(PackHash.OfBytes(archive), pack!.Lock.ArchiveSha256);
        }

        var sas = blob.GenerateSasUri(Azure.Storage.Sas.BlobSasPermissions.Read, DateTimeOffset.UtcNow.AddMinutes(10)).Query;
        using (new EnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING", null))
        using (new EnvironmentVariable("AZURE_STORAGE_SAS_TOKEN", sas))
        {
            using var other = new CacheFolder();
            var (pack, errors) = Resolve(new PackSourceRequest(source, "/"));
            Assert.True(pack is not null, string.Join("\n", errors));
        }

        using (new EnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING", null))
        using (new EnvironmentVariable("AZURE_STORAGE_SAS_TOKEN", null))
        {
            using var other = new CacheFolder();
            var (none, errors) = Resolve(new PackSourceRequest(source, "/"));
            Assert.Null(none);
            Assert.True(errors.Any(e => e.Contains("could not be read from Azure Blob Storage")), string.Join("\n", errors));
        }
    }

    /// <summary>Against the real services: github.com (git and https) and nuget.org. Needs the network.</summary>
    [EmulatorFact("LUNA_TEST_REAL_SERVICES")]
    public void RealServices_GitHubAndNuGetOrg()
    {
        using var cache = new CacheFolder();
        const string repo = "git+https://github.com/YoungMiGo123/ArchitectLuna.git";
        var (git, gitErrors) = Resolve(new PackSourceRequest(repo, "/", Ref: "master", Path: "packs/examples/house-rules"));
        Assert.True(git is not null, string.Join("\n", gitErrors));
        Assert.Equal("examples/house-rules", git!.Pack.Id);
        Assert.Equal(40, git.Lock.Resolved!.Length);

        var zip = $"https://codeload.github.com/YoungMiGo123/ArchitectLuna/zip/{git.Lock.Resolved}";
        var (https, httpsErrors) = Resolve(new PackSourceRequest(zip, "/", Path: $"ArchitectLuna-{git.Lock.Resolved}/packs/examples/house-rules"));
        Assert.True(https is not null, string.Join("\n", httpsErrors));
        Assert.Equal(git.Pack.ContentHash, https!.Pack.ContentHash);

        // Real S3, a public bucket read with no sign-in (AWS open data): fetched, then refused as no pack.
        using (new EnvironmentVariable("AWS_REGION", "us-east-1"))
        using (new EnvironmentVariable("AWS_ACCESS_KEY_ID", null))
        using (new EnvironmentVariable("AWS_SECRET_ACCESS_KEY", null))
        using (new EnvironmentVariable("AWS_PROFILE", "luna-test-no-such-profile"))
        {
            var (_, s3Errors) = Resolve(new PackSourceRequest("s3://noaa-ghcn-pds/csv.gz/1763.csv.gz", "/"));
            Assert.True(s3Errors.Count == 1 && s3Errors[0].Contains("is not a readable .zip, .tar or .tar.gz file"), string.Join("\n", s3Errors));
        }

        // nuget.org has no ArchitectLuna packs yet: a real package resolves and downloads, then is refused for having none.
        var (_, nugetErrors) = Resolve(new PackSourceRequest("nuget:Newtonsoft.Json", "/", Version: "13.0.3"));
        Assert.Contains("the archive has no folder 'architect-pack'", Assert.Single(nugetErrors));
    }

    // ---------- helpers ----------

    private static (PackResolver.Resolved? Pack, IReadOnlyList<string> Errors) Resolve(PackSourceRequest request) =>
        PackResolver.Resolve(request, Key(request.Source) with { Ref = request.Ref, PackageVersion = request.Version, Feed = request.Feed, Path = request.Path }, null);

    private static PackLockEntry Key(string source) => new(string.Empty, string.Empty, source, string.Empty);

    private static string WriteNupkg(PackWorkspace workspace, string feed, string version)
    {
        var folder = workspace.Pack($"src-{version}", PackYaml.Replace("1.0.0", version), ("notes.sbn", $"# notes {version}"));
        var path = Path.Combine(feed, $"acme.rules.{version}.nupkg");
        File.WriteAllBytes(path, PackNupkg.Create(PackLoader.LoadFolder(folder).Pack!, "acme.rules"));
        return path;
    }

    private static byte[] Zip(string folder)
    {
        using var buffer = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(buffer, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(zip, file, Path.GetRelativePath(folder, file).Replace('\\', '/'));
            }
        }

        return buffer.ToArray();
    }

    private static string Git(string directory, params string[] args)
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = directory };
        foreach (var arg in new[] { "-c", "user.name=Luna", "-c", "user.email=luna@example.com", "-c", "commit.gpgsign=false", "-c", "tag.gpgsign=false" }.Concat(args))
        {
            start.ArgumentList.Add(arg);
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        Assert.True(process.ExitCode == 0, $"git {string.Join(' ', args)}: {error}");
        return output;
    }

    /// <summary>A store that serves one archive from memory: shows a new store is one class.</summary>
    private sealed class MemoryStore(byte[] bytes) : IPackSource
    {
        public string Name => "mem";

        public IReadOnlyCollection<string> Settings { get; } = new[] { "sha256" };

        public bool Handles(string source) => source.StartsWith("mem:", StringComparison.Ordinal);

        public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken) => new PackFetch.Archive(bytes) { Resolved = "r1" };
    }
}

/// <summary>Compares two pack entries by source and the settings that pick what is fetched.</summary>
internal sealed class PackSpecFields : IEqualityComparer<PackSpec>
{
    public static readonly PackSpecFields Instance = new();

    public bool Equals(PackSpec? x, PackSpec? y) =>
        (x?.Source, x?.Ref, x?.Version, x?.Feed, x?.Path, x?.Sha256) == (y?.Source, y?.Ref, y?.Version, y?.Feed, y?.Path, y?.Sha256);

    public int GetHashCode(PackSpec obj) => obj.Source.GetHashCode(StringComparison.Ordinal);
}

/// <summary>A fact that runs only when an environment variable is set (an emulator's address, or a switch for the network).</summary>
public sealed class EmulatorFactAttribute : FactAttribute
{
    public EmulatorFactAttribute(string variable)
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(variable)))
        {
            Skip = $"Set {variable} to run it (see docs/packs.md, 'Testing pack sources').";
        }
    }
}

/// <summary>Sets an environment variable for a block, then puts the old value back.</summary>
internal sealed class EnvironmentVariable : IDisposable
{
    private readonly string _name;
    private readonly string? _previous;

    public EnvironmentVariable(string name, string? value)
    {
        _name = name;
        _previous = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
    }

    public void Dispose() => Environment.SetEnvironmentVariable(_name, _previous);
}

/// <summary>Points the pack cache at a temp folder for one test.</summary>
internal sealed class CacheFolder : IDisposable
{
    private readonly string? _previous = Environment.GetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE");
    private readonly string _folder = Directory.CreateTempSubdirectory("luna-cache-").FullName;

    public CacheFolder() => Environment.SetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE", _folder);

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE", _previous);
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>A small http server on the loopback address that answers with a handler.</summary>
internal sealed class TestServer : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly Task _loop;

    public TestServer(Action<HttpListenerContext> handler)
    {
        var socket = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        Url = $"http://127.0.0.1:{port}/";
        _listener.Prefixes.Add(Url);
        _listener.Start();
        _loop = Task.Run(async () =>
        {
            while (_listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _listener.GetContextAsync();
                }
                catch (Exception)
                {
                    return;
                }

                try
                {
                    handler(context);
                }
                finally
                {
                    context.Response.Close();
                }
            }
        });
    }

    public string Url { get; }

    public void Dispose()
    {
        _listener.Stop();
        _listener.Close();
        _loop.Wait(TimeSpan.FromSeconds(5));
    }
}
