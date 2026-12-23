using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.ProtectedRegions;
using ArchitectLuna.Core.Spec;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// The file side of `plan` (dry run): renders the desired model in memory through
/// <see cref="GenerationRunner.Produce"/> and compares it with the solution on disk, without
/// writing (docs/plans/008-ai-native-cli.md, decision 6). Existing generated files are counted as
/// regenerated rather than diffed, because `dotnet format` rewrites them after generation.
/// </summary>
public static class SpecPlanner
{
    public sealed record FileToDelete(string Path, bool HandEdited);

    public sealed record FilePlan(
        bool Scaffold,
        IReadOnlyList<string> Create,
        int Regenerate,
        IReadOnlyList<FileToDelete> Delete,
        IReadOnlyList<string> KeptRegions,
        IReadOnlyList<string> StaleRegions)
    {
        /// <summary>Files edited outside a protected region; apply overwrites them, after copying them to .architect/overwritten/.</summary>
        public IReadOnlyList<string> OverwrittenEdits { get; init; } = Array.Empty<string>();

        /// <summary>Files no longer generated that apply keeps, because they may be hand-edited and nobody allowed removals.</summary>
        public IReadOnlyList<string> Leftovers { get; init; } = Array.Empty<string>();

        /// <summary>Hand-edited files of a renamed entity whose code apply carries to the file with the new name: (old, new).</summary>
        public IReadOnlyList<(string From, string To)> Moved { get; init; } = Array.Empty<(string, string)>();

        /// <summary>How the packs differ from .architect/packs.lock, with the files each one shapes.</summary>
        public IReadOnlyList<Core.Packs.PackChange> PackChanges { get; init; } = Array.Empty<Core.Packs.PackChange>();

        /// <summary>Why rendering failed (a template error, or two templates writing one path); apply would write nothing. Null when it renders.</summary>
        public string? RenderError { get; init; }
    }

    /// <summary>Null when the assessment never got as far as a model (invalid spec, target taken).</summary>
    public static FilePlan? Files(SpecApplier.Assessment assessment)
    {
        if (assessment.Desired is null || assessment.Root is null)
        {
            return null;
        }

        IReadOnlyList<Core.Generation.GeneratedFile> produced;
        try
        {
            produced = GenerationRunner.Produce(assessment.Desired, assessment.Packs);
        }
        catch (ArchitectLuna.Templates.TemplateRenderException ex)
        {
            return new FilePlan(assessment.Action == "create", Array.Empty<string>(), 0, Array.Empty<FileToDelete>(), Array.Empty<string>(), Array.Empty<string>())
            {
                RenderError = ex.Message,
                PackChanges = assessment.PackChanges,
            };
        }

        var packChanges = SpecApplier.WithFiles(assessment.PackChanges, produced);
        if (assessment.Action == "create")
        {
            return new FilePlan(true, produced.Select(f => f.RelativePath).ToList(), 0, Array.Empty<FileToDelete>(), Array.Empty<string>(), Array.Empty<string>()) { PackChanges = packChanges };
        }

        var root = assessment.Root;
        var manifest = ManifestStore.Load(Path.Combine(root, ".architect", "manifest.json"));
        var create = new List<string>();
        var kept = new List<string>();
        var stale = new List<string>();
        var regenerate = 0;

        foreach (var file in produced)
        {
            var fullPath = FullPath(root, file.RelativePath);
            if (!File.Exists(fullPath))
            {
                create.Add(file.RelativePath);
                continue;
            }

            regenerate++;
            var existing = File.ReadAllText(fullPath);
            var known = HandEdits.RegionHashes(manifest, file.RelativePath);
            kept.AddRange(ProtectedRegionMerger.EditedRegions(existing, known).Select(r => $"{file.RelativePath} (region '{r}')"));
            stale.AddRange(ProtectedRegionMerger.MergeTracked(file.Content, existing, known).StaleRegions.Select(r => $"{file.RelativePath} (region '{r}')"));
        }

        var producedPaths = produced.Select(f => f.RelativePath).ToHashSet(StringComparer.Ordinal);
        var moved = RenamedFiles.Pairs(manifest, producedPaths, EfMigrations.EntityRenames(assessment.Desired), GenerationRunner.EntityNames(assessment.Desired))
            .Where(p => File.Exists(FullPath(root, p.From)) && !File.Exists(FullPath(root, p.To)) && HandEdits.In(File.ReadAllText(FullPath(root, p.From)), manifest, p.From))
            .ToList();
        var staleFiles = ManifestPruner.FindStale(manifest, producedPaths).Where(path => moved.All(m => m.From != path)).ToList();
        var leftovers = assessment.AllowRemovals || assessment.Diff?.Removed.Count > 0
            ? new List<string>()
            : staleFiles.Where(path => !ManifestPruner.IsUnedited(root, manifest, path)).ToList();
        var delete = staleFiles.Except(leftovers)
            .Select(path =>
            {
                var fullPath = FullPath(root, path);
                var handEdited = File.Exists(fullPath) && HandEdits.In(File.ReadAllText(fullPath), manifest, path);
                return new FileToDelete(path, handEdited);
            })
            .ToList();

        return new FilePlan(false, create, regenerate, delete, kept, stale)
        {
            OverwrittenEdits = HandEdits.FindOverwritten(root, produced.Where(f => !(f.WriteOnce && File.Exists(FullPath(root, f.RelativePath)))).ToList(), manifest),
            Leftovers = leftovers,
            Moved = moved,
            PackChanges = packChanges,
        };
    }

    private static string FullPath(string root, string relativePath) =>
        Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// The bespoke operations whose handler body somebody still has to write: every one of them for a
    /// new solution; for an existing one, those whose file or region is missing or is still the
    /// generated stub, which throws NotImplementedException.
    /// </summary>
    public static IReadOnlyList<EndpointInfo> HandlersToWrite(ArchitectModel? model, string? root)
    {
        if (model is null)
        {
            return Array.Empty<EndpointInfo>();
        }

        var bespoke = EndpointList.From(model).Where(e => e.Entity is null).ToList();
        if (root is null || !File.Exists(Path.Combine(root, ".architect", "model.yaml")))
        {
            return bespoke;
        }

        var manifest = ManifestStore.Load(Path.Combine(root, ".architect", "manifest.json"));
        var application = GenerationRunner.ContextFor(model).Application;
        return bespoke.Where(e =>
        {
            var slice = application.ForFeature(model.Features.First(f => f.Name == e.Feature));
            var path = $"{slice.ProjectRoot}/{e.Operation}/{e.Operation}Handler.cs";
            var fullPath = FullPath(root, path);
            return !File.Exists(fullPath)
                || !ProtectedRegionMerger.EditedRegions(File.ReadAllText(fullPath), HandEdits.RegionHashes(manifest, path)).Contains("handler-body");
        }).ToList();
    }

    /// <summary>The endpoints the desired model exposes (same routes both adapters generate).</summary>
    public static IReadOnlyList<EndpointInfo> Endpoints(SpecApplier.Assessment assessment) =>
        assessment.Desired is null ? Array.Empty<EndpointInfo>() : EndpointList.From(assessment.Desired);
}
