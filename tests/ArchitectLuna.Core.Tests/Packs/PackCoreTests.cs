using System.Formats.Tar;
using System.IO.Compression;
using ArchitectLuna.Core.Packs;
using Xunit;

namespace ArchitectLuna.Core.Tests.Packs;

/// <summary>A pack folder in a temp directory, deleted afterwards.</summary>
internal sealed class TempPack : IDisposable
{
    public TempPack(string packYaml, params (string Path, string Text)[] files)
    {
        Folder = Path.Combine(Path.GetTempPath(), "luna-pack-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Folder);
        Write("pack.yaml", packYaml);
        foreach (var (path, text) in files)
        {
            Write(path, text);
        }
    }

    public string Folder { get; }

    public void Write(string path, string text)
    {
        var full = Path.Combine(Folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    public void Dispose()
    {
        if (Directory.Exists(Folder))
        {
            Directory.Delete(Folder, recursive: true);
        }
    }
}

/// <summary>Story 14.2: versions and ranges.</summary>
public sealed class PackVersionTests
{
    [Theory]
    [InlineData(">=1.0 <2.0", "1.0.0", true)]
    [InlineData(">=1.0 <2.0", "1.9.9", true)]
    [InlineData(">=1.0 <2.0", "2.0.0", false)]
    [InlineData("^1.2", "1.5.0", true)]
    [InlineData("^1.2", "1.1.0", false)]
    [InlineData("^1.2", "2.0.0", false)]
    [InlineData("~1.2", "1.2.7", true)]
    [InlineData("~1.2", "1.3.0", false)]
    [InlineData("1.x", "1.7.1", true)]
    [InlineData("1.x", "2.0.0", false)]
    [InlineData("1.2.3", "1.2.3", true)]
    [InlineData("*", "9.9.9", true)]
    [InlineData("", "0.1.0", true)]
    public void Range_IncludesWhatItShould(string range, string version, bool included)
    {
        Assert.True(PackVersionRange.TryParse(range, out var parsed));
        Assert.Equal(included, parsed.Includes(PackVersion.Parse(version)));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData(">=one")]
    public void Range_RejectsNonsense(string range) => Assert.False(PackVersionRange.TryParse(range, out _));

    [Fact]
    public void Prerelease_ComesBeforeItsRelease() =>
        Assert.True(PackVersion.Parse("1.0.0-beta.1").CompareTo(PackVersion.Parse("1.0.0")) < 0);
}

/// <summary>Story 14.2: pack.yaml is read key by key, and every error names the file and the field.</summary>
public sealed class PackLoaderTests
{
    private const string Valid = """
        id: acme/house-rules
        version: 1.2.0
        description: Test pack
        engine: ">=1.0 <2.0"
        extends: { id: dotnet-api, version: ^1.0 }
        options:
          auditing: { type: boolean, default: true }
          level: { type: string, values: [low, high], default: low }
        templates:
          - override: shared/validator
            path: templates/validator.sbn
          - fill: handler.members
            path: templates/members.sbn
          - id: acme/house-rules/audit
            path: templates/audit.sbn
            for: entity
            when: options.auditing
            output: "{{ layout.domain.path }}/Audit/{{ entity.name }}Audit.cs"
            ownership: once
        """;

    private static (string, string)[] Templates => new[]
    {
        ("templates/validator.sbn", "x"),
        ("templates/members.sbn", "y"),
        ("templates/audit.sbn", "z"),
    };

    [Fact]
    public void ValidPack_LoadsEverything()
    {
        using var pack = new TempPack(Valid, Templates);
        var result = PackLoader.LoadFolder(pack.Folder);
        Assert.True(result.Success, string.Join("\n", result.Errors));
        var manifest = result.Pack!.Manifest;
        Assert.Equal("acme/house-rules", manifest.Id);
        Assert.Equal("1.2.0", manifest.Version.ToString());
        Assert.Equal(2, manifest.Options.Count);
        Assert.Equal(new[] { PackTemplateKind.Override, PackTemplateKind.Fill, PackTemplateKind.Add }, manifest.Templates.Select(t => t.Kind));
        var added = manifest.Templates[2];
        Assert.Equal(PackScope.Entity, added.Scope);
        Assert.Equal(PackOwnership.Once, added.Ownership);
        Assert.Equal("options.auditing", added.When);
        Assert.StartsWith("sha256:", result.Pack.ContentHash);
    }

    [Fact]
    public void Hash_ChangesWithContent_AndIgnoresLineEndings()
    {
        using var pack = new TempPack(Valid, Templates);
        var first = PackLoader.LoadFolder(pack.Folder).Pack!.ContentHash;
        pack.Write("templates/validator.sbn", "x\r\n");
        var crlf = PackLoader.LoadFolder(pack.Folder).Pack!.ContentHash;
        pack.Write("templates/validator.sbn", "x\n");
        Assert.Equal(crlf, PackLoader.LoadFolder(pack.Folder).Pack!.ContentHash);
        Assert.NotEqual(first, crlf);
    }

    [Theory]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplats: []", "pack.yaml (line 3): pack.templats: unknown key", "Did you mean 'templates'?")]
    [InlineData("version: 1.0.0", "pack.yaml: id: required", null)]
    [InlineData("id: Acme X\nversion: 1.0.0", "id: 'Acme X' should be lower case", null)]
    [InlineData("id: dotnet-api\nversion: 1.0.0", "the built-in pack's id", null)]
    [InlineData("id: acme/x\nversion: one", "version: 'one' is not a version", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\nengine: soon", "engine: 'soon' is not a version range", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplates:\n  - override: shared/validator\n    path: ../outside.sbn", "templates[0].path: '../outside.sbn' must be a path inside the pack folder", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplates:\n  - override: shared/validator\n    path: t.sbn\n    for: entity", "templates[0].for: only a new template", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplates:\n  - id: other/thing\n    path: t.sbn\n    output: a.cs", "a new template's id starts with the pack's id", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplates:\n  - id: acme/x/thing\n    path: t.sbn", "templates[0].output: required for a new template", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplates:\n  - id: acme/x/thing\n    path: t.sbn\n    output: a.cs\n    for: everything", "'everything' should be solution, feature, entity, command, query or a pack key", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplates:\n  - override: a\n    fill: b\n    path: t.sbn", "needs exactly one of 'override'", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\noptions:\n  flag: { type: boolean, default: maybe }", "options.flag.default: 'maybe' should be true or false", null)]
    [InlineData("id: acme/x\nversion: 1.0.0\ntemplates:\n  - override: shared/validator\n    path: missing.sbn", "templates[0].path: 'missing.sbn' is not a file in the pack", null)]
    public void BadManifest_NamesFileAndField(string yaml, string expected, string? hint)
    {
        using var pack = new TempPack(yaml, ("t.sbn", "x"));
        var result = PackLoader.LoadFolder(pack.Folder);
        Assert.False(result.Success);
        var all = string.Join("\n", result.Errors);
        Assert.Contains(expected, all);
        Assert.Contains("pack.yaml", all);
        if (hint is not null)
        {
            Assert.Contains(hint, all);
        }
    }

    [Theory]
    [InlineData("tools/setup.sh")]
    [InlineData("bin/Helper.dll")]
    [InlineData("build/Directory.Build.props")]
    public void FileThatCouldRun_IsRefused(string path)
    {
        using var pack = new TempPack("id: acme/x\nversion: 1.0.0", (path, "echo hi"));
        var result = PackLoader.LoadFolder(pack.Folder);
        Assert.False(result.Success);
        Assert.Contains("could run", string.Join("\n", result.Errors));
    }

    [Fact]
    public void FolderWithoutPackYaml_IsNotAPack()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Assert.Contains("has no pack.yaml", PackLoader.LoadFolder(folder).Errors.Single());
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}

/// <summary>Story 14.4: the lock file and how packs compare with it.</summary>
public sealed class PackLockTests
{
    [Fact]
    public void Lock_RoundTrips()
    {
        var root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            var written = new PackLock
            {
                Packs =
                {
                    new PackLockEntry("dotnet-api", "1.0.0", "builtin", "sha256:aa"),
                    new PackLockEntry("acme/x", "1.1.0", "https://example.com/x.zip", "sha256:bb") { ArchiveSha256 = "cc" },
                },
            };
            written.Save(root);
            var read = PackLock.Load(root)!;
            Assert.Equal(written.Serialize(), read.Serialize());
            Assert.Equal("cc", read.Find("acme/x")!.ArchiveSha256);
            Assert.DoesNotContain("archiveSha256", File.ReadAllText(PackLock.PathIn(root)).Split("acme/x")[0]);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void Compare_FindsAddedChangedAndRemoved()
    {
        var locked = new PackLock
        {
            Packs =
            {
                new PackLockEntry("dotnet-api", "1.0.0", "builtin", "sha256:aa"),
                new PackLockEntry("acme/kept", "1.0.0", "../kept", "sha256:11"),
                new PackLockEntry("acme/edited", "1.0.0", "../edited", "sha256:22"),
                new PackLockEntry("acme/gone", "1.0.0", "../gone", "sha256:33"),
            },
        };
        var now = new[]
        {
            new PackLockEntry("dotnet-api", "1.0.0", "builtin", "sha256:aa"),
            new PackLockEntry("acme/kept", "1.0.0", "../kept", "sha256:11"),
            new PackLockEntry("acme/edited", "1.0.0", "../edited", "sha256:99"),
            new PackLockEntry("acme/new", "0.1.0", "../new", "sha256:44"),
        };

        var changes = PackChange.Compare(locked, now);
        Assert.Equal(new[] { ("acme/edited", PackChange.Changed), ("acme/new", PackChange.Added), ("acme/gone", PackChange.Removed) }, changes.Select(c => (c.Id, c.Kind)));
        Assert.Empty(PackChange.Compare(locked, locked.Packs));
    }
}

/// <summary>Story 14.17: zipped packs, written reproducibly and unpacked safely.</summary>
public sealed class PackArchiveTests
{
    private static LoadedPack Pack(TempPack temp) => PackLoader.LoadFolder(temp.Folder).Pack!;

    [Fact]
    public void Create_IsReproducible_AndExtractsToTheSamePack()
    {
        using var temp = new TempPack("id: acme/x\nversion: 1.0.0", ("templates/a.sbn", "hello"));
        var first = PackArchive.Create(Pack(temp));
        Assert.Equal(PackHash.OfBytes(first), PackHash.OfBytes(PackArchive.Create(Pack(temp))));

        var target = Path.Combine(Path.GetTempPath(), "luna-extract-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var (folder, errors) = PackArchive.Extract(first, target);
            Assert.Empty(errors);
            Assert.Equal(Pack(temp).ContentHash, PackLoader.LoadFolder(folder!).Pack!.ContentHash);
        }
        finally
        {
            Directory.Delete(target, true);
        }
    }

    [Fact]
    public void TarGz_WithOneTopFolder_Extracts()
    {
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip))
        {
            Add(tar, "acme-x-1.0.0/pack.yaml", "id: acme/x\nversion: 1.0.0");
            Add(tar, "acme-x-1.0.0/templates/a.sbn", "hi");
        }

        var target = Path.Combine(Path.GetTempPath(), "luna-extract-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var (folder, errors) = PackArchive.Extract(buffer.ToArray(), target);
            Assert.Empty(errors);
            Assert.EndsWith("acme-x-1.0.0", folder);
            Assert.True(PackLoader.LoadFolder(folder!).Success);
        }
        finally
        {
            Directory.Delete(target, true);
        }
    }

    [Theory]
    [InlineData("../escape.txt", "must stay inside")]
    [InlineData("tools/run.ps1", "could run")]
    public void Zip_WithUnsafeEntries_IsRefused(string entryName, string expected)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using (var writer = new StreamWriter(zip.CreateEntry("pack.yaml").Open()))
            {
                writer.Write("id: acme/x\nversion: 1.0.0");
            }

            using (var writer = new StreamWriter(zip.CreateEntry(entryName).Open()))
            {
                writer.Write("bad");
            }
        }

        var target = Path.Combine(Path.GetTempPath(), "luna-extract-" + Guid.NewGuid().ToString("N")[..8]);
        var (folder, errors) = PackArchive.Extract(buffer.ToArray(), target);
        Assert.Null(folder);
        Assert.Contains(expected, string.Join("\n", errors));
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public void ZipEntryWithExecuteBit_IsRefused()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry("pack.yaml");
            entry.ExternalAttributes = Convert.ToInt32("100755", 8) << 16;
            using var writer = new StreamWriter(entry.Open());
            writer.Write("id: acme/x\nversion: 1.0.0");
        }

        var (folder, errors) = PackArchive.Extract(buffer.ToArray(), Path.Combine(Path.GetTempPath(), "luna-extract-" + Guid.NewGuid().ToString("N")[..8]));
        Assert.Null(folder);
        Assert.Contains("could run", string.Join("\n", errors));
    }

    [Fact]
    public void NotAnArchive_IsRefused() =>
        Assert.Contains("not a .zip, .tar or .tar.gz", PackArchive.Extract("<html>not found</html>"u8.ToArray(), Path.GetTempPath()).Errors.Single());

    private static void Add(TarWriter tar, string name, string text)
    {
        var entry = new PaxTarEntry(TarEntryType.RegularFile, name)
        {
            DataStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text)),
            Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
        };
        tar.WriteEntry(entry);
    }
}
