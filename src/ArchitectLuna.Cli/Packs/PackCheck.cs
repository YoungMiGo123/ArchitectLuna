using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.PackSources;
using ArchitectLuna.Templates;

namespace ArchitectLuna.Cli.Packs;

/// <summary>
/// `packs check`: a pack's build and test step before it is published (docs/plans/024-pattern-packs.md).
/// Loads the pack and layers it over the built-in pack (every template parses, every id and hook it
/// names exists), renders each fixture spec with it in memory, and, given the version published before,
/// says whether the version number fits the change: removing or narrowing anything a spec or another
/// pack can use needs a new major version, adding needs a new minor, anything else a new patch.
/// </summary>
public static class PackCheck
{
    public sealed record Result(int ExitCode, string? Id, string? Version, IReadOnlyList<string> Lines, IReadOnlyList<string> Errors)
    {
        /// <summary>The least version this one should have, given the previous one; null without --previous.</summary>
        public string? NeededVersion { get; init; }
    }

    public static Result Run(string folder, IReadOnlyList<string> specs, string? previous, string? feed = null)
    {
        var lines = new List<string>();
        var loaded = PackLoader.LoadFolder(folder);
        if (!loaded.Success)
        {
            return new Result(ExitCodes.InvalidSpec, null, null, lines, loaded.Errors);
        }

        var pack = loaded.Pack!;
        var manifest = pack.Manifest;
        var errors = new List<string>();
        if (manifest.Extends.Id == PackEngine.BuiltInPackId)
        {
            errors.AddRange(TemplateCatalog.Compose(new[] { new PackLayer(pack, new Dictionary<string, string>()) }).Errors);
        }

        lines.Add($"{pack.DisplayName}: {manifest.Templates.Count} template(s), {manifest.Elements.Count} spec key(s), {manifest.Options.Count} option(s), {manifest.Packages.Count} package(s).");
        lines.AddRange(manifest.Elements.Select(e => $"  key {e.Key} on {string.Join(" or ", e.On.Select(l => l.ToString().ToLowerInvariant()))}"));

        foreach (var spec in specs)
        {
            var output = Directory.CreateTempSubdirectory("luna-pack-check-").FullName;
            try
            {
                var assessment = SpecApplier.Assess(spec, Path.Combine(output, "out"), allowRemovals: false);
                if (!assessment.CanProceed)
                {
                    errors.AddRange(assessment.Errors.Select(e => $"{Path.GetFileName(spec)}: {e}"));
                    continue;
                }

                if (assessment.Packs!.Catalog.Layers.All(l => l.Pack.Id != pack.Id))
                {
                    errors.Add($"{Path.GetFileName(spec)}: doesn't use {pack.Id} (its packs: {string.Join(", ", assessment.Packs.Catalog.Layers.Select(l => l.Pack.Id))}).");
                    continue;
                }

                var files = GenerationRunner.Produce(assessment.Desired!, assessment.Packs);
                var shaped = files.Count(f => f.Packs.Contains(pack.Id, StringComparer.Ordinal));
                lines.Add($"{Path.GetFileName(spec)}: renders {files.Count} file(s), {shaped} of them shaped by {pack.Id}.");
            }
            catch (TemplateRenderException ex)
            {
                errors.Add($"{Path.GetFileName(spec)}: {ex.Message}");
            }
            finally
            {
                Directory.Delete(output, recursive: true);
            }
        }

        string? needed = null;
        if (previous is not null)
        {
            var (old, problems) = LoadPrevious(previous, feed);
            errors.AddRange(problems);
            if (old is not null)
            {
                var (bump, reasons) = Compare(old, pack);
                var required = bump switch
                {
                    Bump.Major => new PackVersion(old.Manifest.Version.Major + 1, 0, 0),
                    Bump.Minor => new PackVersion(old.Manifest.Version.Major, old.Manifest.Version.Minor + 1, 0),
                    _ => new PackVersion(old.Manifest.Version.Major, old.Manifest.Version.Minor, old.Manifest.Version.Patch + 1),
                };
                needed = required.ToString();
                lines.Add($"Since {old.DisplayName}: a {bump.ToString().ToLowerInvariant()} change.");
                lines.AddRange(reasons.Select(r => "  " + r));
                if (old.ContentHash == pack.ContentHash)
                {
                    lines.Add("  Nothing changed: no new version is needed.");
                    needed = old.Manifest.Version.ToString();
                }
                else if (manifest.Version.CompareTo(required) < 0)
                {
                    errors.Add($"version {manifest.Version} is too low: after {old.Manifest.Version}, a {bump.ToString().ToLowerInvariant()} change needs {required} or later.");
                }
            }
        }

        return new Result(errors.Count == 0 ? ExitCodes.Ok : ExitCodes.InvalidSpec, pack.Id, manifest.Version.ToString(), lines, errors) { NeededVersion = needed };
    }

    private enum Bump
    {
        Patch,
        Minor,
        Major,
    }

    /// <summary>The published version: a folder, or any pack source (https, git+, nuget:id@version, s3://, azblob://).</summary>
    private static (LoadedPack? Pack, IReadOnlyList<string> Errors) LoadPrevious(string previous, string? feed)
    {
        string? version = null;
        var source = previous;
        if (previous.StartsWith("nuget:", StringComparison.Ordinal) && previous.IndexOf('@') is var at and > 0)
        {
            (source, version) = (previous[..at], previous[(at + 1)..]);
        }

        var request = new PackSourceRequest(source, Directory.GetCurrentDirectory(), Version: version, Feed: feed);
        var (resolved, errors) = PackResolver.Resolve(request, new PackLockEntry(string.Empty, string.Empty, source, string.Empty) { PackageVersion = version, Feed = feed }, null);
        return (resolved?.Pack, errors.Select(e => $"--previous: {e}").ToList());
    }

    /// <summary>What a spec or another pack could notice between two versions, and the bump it needs.</summary>
    private static (Bump Bump, IReadOnlyList<string> Reasons) Compare(LoadedPack old, LoadedPack now)
    {
        var reasons = new List<(Bump, string)>();
        void Note(Bump bump, string reason) => reasons.Add((bump, reason));

        if (old.Id != now.Id)
        {
            Note(Bump.Major, $"the id changed from {old.Id} to {now.Id}");
        }

        foreach (var key in old.Manifest.Elements)
        {
            var same = now.Manifest.Elements.FirstOrDefault(e => e.Name == key.Name);
            if (same is null)
            {
                Note(Bump.Major, $"spec key {key.Key} was removed");
            }
            else if (key.On.Except(same.On).Any())
            {
                Note(Bump.Major, $"spec key {key.Key} can no longer go on {string.Join(", ", key.On.Except(same.On)).ToLowerInvariant()}");
            }
        }

        foreach (var key in now.Manifest.Elements.Where(e => old.Manifest.Elements.All(o => o.Name != e.Name)))
        {
            Note(Bump.Minor, $"spec key {key.Key} was added");
        }

        foreach (var option in old.Manifest.Options)
        {
            var same = now.Manifest.Options.FirstOrDefault(o => o.Name == option.Name);
            if (same is null)
            {
                Note(Bump.Major, $"option {option.Name} was removed");
            }
            else if (same.Type != option.Type || (same.Values.Count > 0 && option.Values.Except(same.Values).Any()))
            {
                Note(Bump.Major, $"option {option.Name} takes fewer values than before");
            }
            else if (same.Default != option.Default)
            {
                Note(Bump.Minor, $"option {option.Name}'s default changed from {option.Default ?? "none"} to {same.Default ?? "none"}");
            }
        }

        foreach (var option in now.Manifest.Options.Where(o => old.Manifest.Options.All(p => p.Name != o.Name)))
        {
            Note(Bump.Minor, $"option {option.Name} was added");
        }

        var oldPublic = old.Manifest.Templates.Where(t => t.Kind == PackTemplateKind.Add && t.Public).Select(t => t.Target).ToHashSet(StringComparer.Ordinal);
        var nowPublic = now.Manifest.Templates.Where(t => t.Kind == PackTemplateKind.Add && t.Public).Select(t => t.Target).ToHashSet(StringComparer.Ordinal);
        foreach (var id in oldPublic.Except(nowPublic))
        {
            Note(Bump.Major, $"public template {id} was removed (a pack that overrides it would break)");
        }

        foreach (var id in nowPublic.Except(oldPublic))
        {
            Note(Bump.Minor, $"template {id} was added");
        }

        if (old.Manifest.ElementsSchema is { } oldSchema && now.Manifest.ElementsSchema is { } nowSchema && old.Files[oldSchema] != now.Files[nowSchema])
        {
            Note(Bump.Minor, "the spec keys' schema changed: if it now refuses a value it took before, make this a major version");
        }

        if (!old.Manifest.Packages.Select(p => $"{p.Id} {p.Version}").SequenceEqual(now.Manifest.Packages.Select(p => $"{p.Id} {p.Version}")))
        {
            Note(Bump.Minor, "the packages it adds changed");
        }

        var templateTextChanged = now.Files.Where(f => f.Key != PackEngine.ManifestFileName && f.Key.EndsWith(".sbn", StringComparison.Ordinal))
            .Any(f => !old.Files.TryGetValue(f.Key, out var text) || text != f.Value);
        if (templateTextChanged)
        {
            Note(Bump.Patch, "template text changed (the generated code changes when a service updates)");
        }

        return reasons.Count == 0 ? (Bump.Patch, Array.Empty<string>()) : (reasons.Max(r => r.Item1), reasons.OrderByDescending(r => r.Item1).Select(r => r.Item2).ToList());
    }
}
