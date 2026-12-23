using System.Net;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Packs;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.PackSources;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests.Packs;

/// <summary>
/// Stories 13.1, 14.4 and 14.17 through `plan`, `apply` and the generation run, without dotnet:
/// packs reported against the lock, --locked, nothing written when a template fails, files a team
/// owns once written, and packs downloaded from a URL into the cache and used offline.
/// </summary>
[Collection(PackCacheCollection.Name)]
public sealed class PackApplyTests
{
    private const string PackYaml = """
        id: acme/rules
        version: 1.0.0
        templates:
          - fill: validator.rules
            path: rules.sbn
          - id: acme/rules/notes
            path: notes.sbn
            output: docs/rules.md
            ownership: once
        """;

    private static string Spec(string packSource) => $"""
        solution: Shop
        adapter: mediator
        persistence: in-memory
        packs:
          - source: {packSource}
        features:
          - name: Products
            entities:
              - name: Product
                fields:
                  - name: Name
                    type: string
                    rules: [NotEmpty()]
        """;

    [Fact]
    public void Plan_ReportsANewPack_AndTheFilesItShapes_AndLockedRefusesIt()
    {
        using var workspace = new PackWorkspace();
        workspace.Pack("rules", PackYaml, ("rules.sbn", "        // house rule"), ("notes.sbn", "# notes"));
        var specPath = Path.Combine(workspace.Root, "shop.yaml");
        File.WriteAllText(specPath, Spec("./rules"));

        var assessment = SpecApplier.Assess(specPath, Path.Combine(workspace.Root, "out"), allowRemovals: false);
        Assert.True(assessment.CanProceed, string.Join("\n", assessment.Errors));
        Assert.Equal("./rules", assessment.Spec!.Packs.Single().Source);
        Assert.Equal("../../rules", assessment.Desired!.Packs!.Single().Source);
        var change = Assert.Single(assessment.PackChanges);
        Assert.Equal(("acme/rules", PackChange.Added), (change.Id, change.Kind));

        var files = SpecPlanner.Files(assessment)!;
        var shaped = Assert.Single(files.PackChanges).Files;
        Assert.Contains("docs/rules.md", shaped);
        Assert.Contains(shaped, f => f.EndsWith("CreateProductValidator.cs"));
        Assert.DoesNotContain(shaped, f => f.EndsWith("Handler.cs"));

        var json = SpecReports.PlanJson(assessment, files, SpecPlanner.Endpoints(assessment));
        Assert.Equal("acme/rules", json["packs"]!["changes"]![0]!["id"]!.GetValue<string>());

        var locked = SpecApplier.Assess(specPath, Path.Combine(workspace.Root, "out"), allowRemovals: false, locked: true);
        Assert.Equal(ExitCodes.Refused, locked.ExitCode);
        Assert.Equal(CliErrorCodes.PacksNotLocked, locked.Errors.Single().Code);
    }

    [Fact]
    public void Apply_WithAFailingTemplate_WritesNothing_NotEvenTheSolutionFolder()
    {
        using var workspace = new PackWorkspace();
        workspace.Pack("rules", PackYaml, ("rules.sbn", "        // {{ no_such_thing }}"), ("notes.sbn", "# notes"));
        var specPath = Path.Combine(workspace.Root, "shop.yaml");
        File.WriteAllText(specPath, Spec("./rules"));
        var output = Path.Combine(workspace.Root, "out");

        var result = SpecApplier.Apply(new SpecApplier.Options(specPath, output, AllowRemovals: false, Format: false));

        Assert.Equal(ExitCodes.Failed, result.ExitCode);
        var error = Assert.Single(result.Errors);
        Assert.Equal(CliErrorCodes.TemplateFailed, error.Code);
        Assert.Contains("no_such_thing", error.Message);
        Assert.Contains("rules.sbn", error.Message);
        Assert.False(Directory.Exists(Path.Combine(output, "Shop")));
    }

    [Fact]
    public void Generate_WithAFailingPack_WritesNothing_AndAOnceFileIsTheTeamsAfterItIsWritten()
    {
        using var workspace = new PackWorkspace();
        var pack = workspace.Pack("rules", PackYaml, ("rules.sbn", "        // house rule"), ("notes.sbn", "# notes for {{ solution.name }}"));
        var root = Path.Combine(workspace.Root, "Shop");
        var modelPath = Path.Combine(root, ".architect", "model.yaml");
        Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
        var model = GenerationTestHarness.ModelFrom(Spec(pack).Replace($"packs:\n  - source: {pack}\n", string.Empty));
        model.Packs = new List<ArchitectLuna.Core.Model.PackReference> { new() { Source = "../rules" } };
        ModelSerializer.Save(modelPath, model);
        ManifestStore.Save(Path.Combine(root, ".architect", "manifest.json"), new GenerationManifest());

        var first = GenerationRunner.Run(root, modelPath, new GenerationRunner.Options(Format: false));
        Assert.True(first.Success);
        var notes = Path.Combine(root, "docs", "rules.md");
        Assert.Equal("# notes for Shop", File.ReadAllText(notes));
        var validator = Directory.GetFiles(root, "CreateProductValidator.cs", SearchOption.AllDirectories).Single();
        Assert.Contains("// house rule", File.ReadAllText(validator));

        File.WriteAllText(notes, "# our own notes");
        Assert.True(GenerationRunner.Run(root, modelPath, new GenerationRunner.Options(Format: false)).Success);
        Assert.Equal("# our own notes", File.ReadAllText(notes));

        // Break the pack: the run stops before anything is written.
        File.WriteAllText(Path.Combine(pack, "rules.sbn"), "        // {{ oops }}");
        var stamp = File.GetLastWriteTimeUtc(validator);
        var before = File.ReadAllText(validator);
        Assert.False(GenerationRunner.Run(root, modelPath, new GenerationRunner.Options(Format: false)).Success);
        Assert.Equal(before, File.ReadAllText(validator));
        Assert.Equal(stamp, File.GetLastWriteTimeUtc(validator));
    }

    [Fact]
    public void UrlPack_IsDownloadedOnce_UsedOfflineFromTheCache_AndPinnedByItsHash()
    {
        using var workspace = new PackWorkspace();
        var folder = workspace.Pack("rules", PackYaml, ("rules.sbn", "        // house rule"), ("notes.sbn", "# notes"));
        var archive = PackArchive.Create(PackLoader.LoadFolder(folder).Pack!);
        var sha256 = PackHash.OfBytes(archive);

        using var cache = new CacheFolder();
        string url;
        using (var server = new OneFileServer(archive))
        {
            url = server.Url;
            var (pack, errors) = ResolveUrl(url, url, sha256, null);
            Assert.True(pack is not null, string.Join("\n", errors));
            Assert.Equal(sha256, pack!.Lock.ArchiveSha256);
            Assert.Equal("acme/rules", pack.Pack.Id);
            Assert.Equal(1, server.Requests);

            // Another archive at the same address, while the spec pins the first: stops, naming both hashes.
            server.Bytes = PackArchive.Create(PackLoader.LoadFolder(workspace.Pack("other", PackYaml.Replace("1.0.0", "1.1.0"), ("rules.sbn", "x"), ("notes.sbn", "y"))).Pack!);
            var (none, mismatch) = ResolveUrl(url + "?v=2", url + "?v=2", sha256, null);
            Assert.Null(none);
            Assert.Contains($"the spec's sha256 expects {sha256}", Assert.Single(mismatch));
        }

        // Server gone: the lock's hash finds the cached copy.
        var locked = new PackLock { Packs = { new PackLockEntry("acme/rules", "1.0.0", url, "sha256:x") { ArchiveSha256 = sha256 } } };
        var (offline, offlineErrors) = ResolveUrl(url, url, null, locked);
        Assert.True(offline is not null, string.Join("\n", offlineErrors));
        Assert.Equal("acme/rules", offline!.Pack.Id);
    }

    [Theory]
    [InlineData("http://example.com/pack.zip", "only https")]
    [InlineData("ftp://example.com/pack.zip", "no pack source reads 'ftp' addresses")]
    public void OnlyHttps_OrHttpOnLoopback(string url, string message)
    {
        using var cache = new CacheFolder();
        var (pack, errors) = ResolveUrl(url, url, null, null);
        Assert.Null(pack);
        Assert.Contains(message, errors.Single());
    }

    private static (PackResolver.Resolved? Pack, IReadOnlyList<string> Errors) ResolveUrl(string url, string lockSource, string? sha256, PackLock? locked) =>
        PackResolver.Resolve(new PackSourceRequest(url, "/", Sha256: sha256), new PackLockEntry(string.Empty, string.Empty, lockSource, string.Empty), locked);

    /// <summary>Points the pack cache at a temp folder for one test.</summary>
    private sealed class CacheFolder : IDisposable
    {
        private readonly string? _previous = Environment.GetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE");
        private readonly string _folder = Directory.CreateTempSubdirectory("luna-cache-").FullName;

        public CacheFolder() => Environment.SetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE", _folder);

        public void Dispose()
        {
            Environment.SetEnvironmentVariable("ARCHITECT_LUNA_PACK_CACHE", _previous);
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>Serves one file over http on the loopback address.</summary>
    private sealed class OneFileServer : IDisposable
    {
        private readonly HttpListener _listener = new();
        private readonly Task _loop;

        public OneFileServer(byte[] bytes)
        {
            Bytes = bytes;
            var port = FreePort();
            Url = $"http://127.0.0.1:{port}/acme-rules-1.0.0.zip";
            _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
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

                    Requests++;
                    context.Response.ContentLength64 = Bytes.Length;
                    await context.Response.OutputStream.WriteAsync(Bytes);
                    context.Response.Close();
                }
            });
        }

        public string Url { get; }

        public byte[] Bytes { get; set; }

        public int Requests { get; private set; }

        public void Dispose()
        {
            _listener.Stop();
            _listener.Close();
            _loop.Wait(TimeSpan.FromSeconds(5));
        }

        private static int FreePort()
        {
            var socket = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            socket.Start();
            var port = ((IPEndPoint)socket.LocalEndpoint).Port;
            socket.Stop();
            return port;
        }
    }
}

/// <summary>Tests that change the pack cache's environment variable run one at a time.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PackCacheCollection
{
    public const string Name = "pack cache";
}
