using System.Text.RegularExpressions;
using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using Spectre.Console;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// `apply`: one spec file in, a whole solution out (docs/plans/007-spec-file-apply.md). The first
/// run scaffolds the solution exactly as `new api` would, saves the spec's model and generates
/// everything; later runs compare the spec with the solution, refuse settings that can't change
/// after scaffolding and (unless allowed) removals, then save the new model and regenerate through
/// the same <see cref="GenerationRunner"/> every other command uses. Every check happens before
/// anything is written.
/// </summary>
public static partial class SpecApplier
{
    /// <summary>The CLI's own option values, handed to Core's loader (Core names no adapters/providers).</summary>
    public static SpecVocabulary Vocabulary { get; } = new(
        Adapter: new SpecOption(AdapterRegistry.KnownAdapters, "mediator", AdapterRegistry.RetiredAdapters),
        Persistence: new SpecOption(PersistenceRegistry.KnownProviders, "in-memory"),
        Framework: new SpecOption(TargetFrameworks.Supported, TargetFrameworks.Default),
        SolutionFormat: new SpecOption(SolutionFiles.KnownFormats, "slnx"));

    public sealed record Options(string SpecPath, string? OutputDirectory, bool AllowRemovals, bool Format);

    public static int Apply(Options options)
    {
        var specPath = Path.GetFullPath(options.SpecPath);
        if (!File.Exists(specPath))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Spec file '{options.SpecPath}' was not found.[/]");
            return 1;
        }

        var loaded = SpecLoader.LoadFile(specPath, Vocabulary);
        if (!loaded.Success)
        {
            return Fail($"{Path.GetFileName(specPath)} has errors:", loaded.Errors);
        }

        var spec = loaded.Spec!;
        var persistence = PersistenceRegistry.ParseProvider(spec.Persistence);
        var root = ResolveRoot(specPath, spec, options.OutputDirectory);
        var modelPath = Path.Combine(root, ".architect", "model.yaml");

        return File.Exists(modelPath)
            ? Reapply(root, modelPath, spec, persistence, options)
            : ApplyNew(root, modelPath, spec, persistence, options);
    }

    /// <summary>
    /// The spec's own folder when it already is a solution root (the spec lives inside the
    /// solution); otherwise <c>&lt;output or spec folder&gt;/&lt;solution&gt;</c>, where `new api`
    /// would have created it.
    /// </summary>
    public static string ResolveRoot(string specPath, SolutionSpec spec, string? outputDirectory)
    {
        var specDirectory = Path.GetDirectoryName(specPath)!;
        if (outputDirectory is null && File.Exists(Path.Combine(specDirectory, ".architect", "model.yaml")))
        {
            return specDirectory;
        }

        return Path.Combine(Path.GetFullPath(outputDirectory ?? specDirectory), spec.Solution);
    }

    private static int ApplyNew(string root, string modelPath, SolutionSpec spec, PersistenceProvider persistence, Options options)
    {
        if (Directory.Exists(root))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]'{root}' already exists but isn't an ArchitectLuna solution (no .architect/model.yaml). Pick another --output folder or remove it.[/]");
            return 1;
        }

        var built = SpecModelBuilder.Build(spec, persistence);
        if (!built.Success)
        {
            return Fail("The spec describes a model that isn't valid:", built.Errors);
        }

        if (TargetFrameworks.MissingSdkError(spec.Framework) is { } missingSdk)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{missingSdk}[/]");
            return 1;
        }

        Timings.Step("scaffold (new solution, projects, packages)", () =>
            SolutionScaffolder.Scaffold(
                Path.GetDirectoryName(root)!,
                spec.Solution,
                spec.Adapter,
                spec.Persistence,
                built.Model!.Layout!.Value,
                built.Model.ApiStyle,
                format: false,
                applyMode: built.Model.Database.ApplyMode,
                targetFramework: spec.Framework,
                solutionFormat: SolutionFiles.Parse(spec.SolutionFormat)));

        ModelSerializer.Save(modelPath, built.Model);
        var outcome = GenerationRunner.Run(root, modelPath, new GenerationRunner.Options(options.Format));
        if (!outcome.Success)
        {
            return 1;
        }

        var entities = built.Model.Features.Sum(f => f.Entities.Count);
        AnsiConsole.MarkupLineInterpolated($"[green]Created {spec.Solution} at {root} from {Path.GetFileName(options.SpecPath)}: {built.Model.Features.Count} feature(s) and {entities} entity(s) (adapter: {spec.Adapter}, persistence: {spec.Persistence}, architecture: {spec.Architecture}, api-style: {spec.ApiStyle}, framework: {spec.Framework}, solution format: {spec.SolutionFormat}).[/]");
        return 0;
    }

    private static int Reapply(string root, string modelPath, SolutionSpec spec, PersistenceProvider persistence, Options options)
    {
        var current = ModelSerializer.Load(modelPath);
        if (AdapterRegistry.RetiredMessage(current.Adapter) is { } retired)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{retired}[/]");
            return 1;
        }

        var conflicts = ScaffoldConflicts(root, current, spec, persistence);
        if (conflicts.Count > 0)
        {
            return Fail(
                "The spec changes settings that are fixed once a solution is scaffolded (changing them needs a new solution):",
                conflicts);
        }

        var built = SpecModelBuilder.Build(spec, persistence, current.SchemaVersion);
        if (!built.Success)
        {
            return Fail("The spec describes a model that isn't valid:", built.Errors);
        }

        var diff = SpecDiff.Compare(current, built.Model!);
        if (diff.Removed.Count > 0 && !options.AllowRemovals)
        {
            return Fail(
                "The spec removes these, which deletes their generated code. Nothing was changed. Re-run with --allow-removals to go ahead (files with hand-edited code are copied to .architect/removed/ first):",
                diff.Removed);
        }

        ModelSerializer.Save(modelPath, built.Model!);
        var outcome = GenerationRunner.Run(root, modelPath, new GenerationRunner.Options(options.Format, PruneStaleFiles: options.AllowRemovals));
        if (!outcome.Success)
        {
            return 1;
        }

        if (diff.IsEmpty)
        {
            AnsiConsole.MarkupLineInterpolated($"[green]{spec.Solution} already matches {Path.GetFileName(options.SpecPath)}; regenerated with no model changes.[/]");
            return 0;
        }

        AnsiConsole.MarkupLineInterpolated($"[green]Updated {spec.Solution} from {Path.GetFileName(options.SpecPath)}:[/]");
        foreach (var (label, items) in new[] { ("added", diff.Added), ("changed", diff.Changed), ("removed", diff.Removed) })
        {
            foreach (var item in items)
            {
                AnsiConsole.MarkupLineInterpolated($"  [green]{label}:[/] {item}");
            }
        }

        return 0;
    }

    /// <summary>
    /// Settings fixed at scaffold time: solution name, adapter, persistence, architecture and API
    /// style (from the model), framework (from Directory.Build.props) and solution file format
    /// (from the solution file on disk).
    /// </summary>
    public static IReadOnlyList<string> ScaffoldConflicts(string root, ArchitectModel current, SolutionSpec spec, PersistenceProvider persistence)
    {
        var conflicts = new List<string>();
        void Check(string name, string currentValue, string specValue)
        {
            if (!string.Equals(currentValue, specValue, StringComparison.Ordinal))
            {
                conflicts.Add($"{name}: the solution has '{currentValue}', the spec says '{specValue}'");
            }
        }

        Check("solution", current.SolutionName, spec.Solution);
        Check("adapter", current.Adapter, spec.Adapter);
        if (current.Persistence != persistence)
        {
            Check("persistence", PersistenceName(current.Persistence), spec.Persistence);
        }

        Check("architecture", SpecModelBuilder.ToSpecValue(current.Layout), spec.Architecture);
        Check("apiStyle", SpecModelBuilder.ToSpecValue(current.ApiStyle), spec.ApiStyle);

        if (CurrentFramework(root) is { } framework)
        {
            Check("framework", framework, spec.Framework);
        }

        if (SolutionFiles.Find(root, current.SolutionName) is { } solutionFile)
        {
            Check("solutionFormat", Path.GetExtension(solutionFile).TrimStart('.'), spec.SolutionFormat);
        }

        return conflicts;
    }

    /// <summary>The CLI/spec name of a persistence provider, e.g. <c>efcore-postgres</c>.</summary>
    public static string PersistenceName(PersistenceProvider provider) =>
        PersistenceRegistry.KnownProviders.FirstOrDefault(p => PersistenceRegistry.ParseProvider(p) == provider) ?? provider.ToString();

    /// <summary>The solution's target framework, read from Directory.Build.props (null if it can't be read).</summary>
    public static string? CurrentFramework(string root)
    {
        var props = Path.Combine(root, "Directory.Build.props");
        if (!File.Exists(props))
        {
            return null;
        }

        var match = TargetFrameworkPattern().Match(File.ReadAllText(props));
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static int Fail(string heading, IEnumerable<string> lines)
    {
        AnsiConsole.MarkupLineInterpolated($"[red]{heading}[/]");
        foreach (var line in lines)
        {
            AnsiConsole.MarkupLineInterpolated($"  [red]- {line}[/]");
        }

        return 1;
    }

    [GeneratedRegex("<TargetFramework>([^<]+)</TargetFramework>")]
    private static partial Regex TargetFrameworkPattern();
}
