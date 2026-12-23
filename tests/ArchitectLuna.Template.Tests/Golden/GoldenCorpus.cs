using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;

namespace ArchitectLuna.Template.Tests.Golden;

/// <summary>
/// The golden output corpus (story 14.1, plan 019): every byte the generator writes for the sample
/// specs, in every adapter × persistence × architecture × API style combination, rendered in
/// memory without <c>dotnet</c>. <c>tests/golden/&lt;spec&gt;.txt</c> lists each file's SHA-256 per
/// combination (readable in a diff); <c>tests/golden/&lt;spec&gt;.blobs.gz</c> holds each distinct
/// file content once, so a failing test can show the first line that differs.
/// <para>
/// Covered: everything <see cref="GenerationRunner.Produce"/> writes (what packs change), plus the
/// scaffold-time files built in memory (foundation, empty persistence, Migrations, Aspire, Docker,
/// README, AGENTS.md and docs). Project and solution files are written by the scaffolder and the
/// dotnet CLI, so they come in with story 14.9.
/// </para>
/// </summary>
public static class GoldenCorpus
{
    public static readonly string[] Specs = { "auto-workshop", "custom-operations", "fields-and-rules" };

    public static readonly string[] Architectures = { "clean-architecture", "vertical-slice" };

    public static readonly string[] ApiStyles = { "minimal-api", "controllers" };

    /// <summary>One combination of the four fixed settings.</summary>
    public sealed record Combination(string Adapter, string Persistence, string Architecture, string ApiStyle)
    {
        public override string ToString() => $"{Adapter} {Persistence} {Architecture} {ApiStyle}";
    }

    public static IEnumerable<Combination> Combinations() =>
        from adapter in AdapterRegistry.KnownAdapters
        from persistence in PersistenceRegistry.KnownProviders
        from architecture in Architectures
        from apiStyle in ApiStyles
        select new Combination(adapter, persistence, architecture, apiStyle);

    public static string RepoRoot([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", ".."));

    public static string GoldenDirectory => Path.Combine(RepoRoot(), "tests", "golden");

    public static SolutionSpec LoadSpec(string specName)
    {
        var path = Path.Combine(RepoRoot(), "samples", specName, "solution.yaml");
        var loaded = SpecLoader.LoadFile(path, SpecApplier.Vocabulary);
        if (!loaded.Success)
        {
            throw new InvalidOperationException($"{specName}: {string.Join("; ", loaded.Errors)}");
        }

        return loaded.Spec!;
    }

    /// <summary>Every file for one spec in one combination, or the model errors when the combination isn't valid for the spec.</summary>
    public static (IReadOnlyList<GeneratedFile> Files, string? Invalid) Render(SolutionSpec spec, Combination combination)
    {
        spec = spec with
        {
            Adapter = combination.Adapter,
            Persistence = combination.Persistence,
            Architecture = combination.Architecture,
            ApiStyle = combination.ApiStyle,
            ApiVersion = spec.ApiVersion ?? SolutionSpec.DefaultApiVersion,
        };
        var provider = PersistenceRegistry.ParseProvider(spec.Persistence);
        var built = SpecModelBuilder.Build(spec, provider);
        if (!built.Success)
        {
            return (Array.Empty<GeneratedFile>(), string.Join("; ", built.Errors));
        }

        var model = built.Model!;
        model.Database.MigrationsProject = InfrastructureFiles.NeedsConnectionString(provider);

        var files = new List<GeneratedFile>(Scaffold(model, spec));
        files.AddRange(GenerationRunner.Produce(model));
        return (files, null);
    }

    /// <summary>The scaffold-time files that are built in memory (see <see cref="SolutionScaffolder.Scaffold"/>).</summary>
    private static IEnumerable<GeneratedFile> Scaffold(ArchitectModel model, SolutionSpec spec)
    {
        var name = model.SolutionName;
        var provider = model.Persistence;
        var layout = model.Layout!.Value;
        var solutionFile = SolutionFiles.FileName(name, SolutionFiles.Parse(spec.SolutionFormat));
        var context = GenerationRunner.ContextFor(new ArchitectModel
        {
            SolutionName = name,
            Namespace = model.Namespace,
            Adapter = model.Adapter,
            Persistence = provider,
            Layout = layout,
            ApiStyle = model.ApiStyle,
            ApiVersion = model.ApiVersion,
            Database = model.Database,
        });
        var persistence = PersistenceRegistry.Resolve(spec.Persistence);

        foreach (var file in FoundationFiles.BuildAll(context, model.Adapter, model.ApiStyle))
        {
            yield return Scaffolded(file);
        }

        foreach (var file in persistence.GenerateSolutionPersistence(context, Array.Empty<EntityReference>(), model.Database.ApplyMode))
        {
            yield return Scaffolded(file);
        }

        if (model.Database.MigrationsProject)
        {
            foreach (var file in MigrationsFiles.BuildAll(context, provider, spec.Framework))
            {
                yield return Scaffolded(file);
            }
        }

        foreach (var file in AspireFiles.BuildAll(name, provider, spec.Framework))
        {
            yield return Scaffolded(file);
        }

        yield return new("(scaffold) Dockerfile", InfrastructureFiles.Dockerfile(name, solutionFile, spec.Framework, model.Database.MigrationsProject));
        yield return new("(scaffold) docker-compose.yml", InfrastructureFiles.DockerCompose(name, provider));
        yield return new("(scaffold) .editorconfig", InfrastructureFiles.EditorConfig());
        yield return new("(scaffold) README.md", SolutionReadme.Build(new SolutionReadme.Settings(name, model.Adapter, spec.Persistence, layout, model.ApiStyle, model.Database.ApplyMode, spec.Framework, solutionFile)));
        yield return new("(scaffold) AGENTS.md", AgentFiles.AgentsMd(name, model.Adapter, spec.Persistence, layout, solutionFile));
        yield return new("(scaffold) docs/architecture.md", InfrastructureFiles.ArchitectureDoc(name, model.Adapter, spec.Persistence, layout));
        yield return new("(scaffold) docs/local-development.md", InfrastructureFiles.LocalDevelopmentDoc(name, provider));
    }

    private static GeneratedFile Scaffolded(GeneratedFile file) => file with { RelativePath = "(scaffold) " + file.RelativePath };

    /// <summary>Characters of the SHA-256 kept per file: plenty to tell contents apart, half the size on disk.</summary>
    public const int HashLength = 16;

    public static string Hash(string content) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content))).ToLowerInvariant()[..HashLength];

    /// <summary>The corpus file's text: one section per combination, one <c>hash  path</c> line per file in output order.</summary>
    public static string HashList(string specName, out Dictionary<string, string> blobs)
    {
        var spec = LoadSpec(specName);
        blobs = new Dictionary<string, string>(StringComparer.Ordinal);
        var text = new StringBuilder();
        text.Append("# Golden output corpus for samples/").Append(specName).Append(" (story 14.1). Update: tests/golden/update.sh\n");
        foreach (var combination in Combinations())
        {
            text.Append("\n[").Append(combination).Append("]\n");
            var (files, invalid) = Render(spec, combination);
            if (invalid is not null)
            {
                text.Append("invalid: ").Append(invalid.Replace('\n', ' ')).Append('\n');
                continue;
            }

            foreach (var file in files)
            {
                var hash = Hash(file.Content);
                blobs[hash] = file.Content;
                text.Append(hash).Append("  ").Append(file.RelativePath).Append('\n');
            }
        }

        return text.ToString();
    }

    public static void WriteBlobs(string path, IReadOnlyDictionary<string, string> blobs)
    {
        using var stream = File.Create(path);
        using var gzip = new GZipStream(stream, CompressionLevel.SmallestSize);
        using var writer = new BinaryWriter(gzip, Encoding.UTF8);
        foreach (var (hash, content) in blobs.OrderBy(b => b.Key, StringComparer.Ordinal))
        {
            writer.Write(hash);
            writer.Write(content);
        }
    }

    public static Dictionary<string, string> ReadBlobs(string path)
    {
        var blobs = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(path))
        {
            return blobs;
        }

        using var stream = File.OpenRead(path);
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new BinaryReader(gzip, Encoding.UTF8);
        while (true)
        {
            string hash;
            try
            {
                hash = reader.ReadString();
            }
            catch (EndOfStreamException)
            {
                break;
            }

            blobs[hash] = reader.ReadString();
        }

        return blobs;
    }
}
