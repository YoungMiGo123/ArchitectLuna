using System.Text.RegularExpressions;
using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Packs;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// `apply`: one spec file in, a whole solution out (docs/plans/007-spec-file-apply.md). The first
/// run scaffolds the solution exactly as `new api` would, saves the spec's model and generates
/// everything; later runs compare the spec with the solution, refuse settings that can't change
/// after scaffolding and (unless allowed) removals, then save the new model and regenerate through
/// the same <see cref="GenerationRunner"/> every other command uses.
/// <para>
/// Every check happens in <see cref="Assess"/>, before anything is written, and returns a result
/// instead of printing, so `apply`, `plan` (dry run) and `--json` share one code path
/// (docs/plans/008-ai-native-cli.md). Printing is the commands' job.
/// </para>
/// </summary>
public static partial class SpecApplier
{
    /// <summary>The CLI's own option values, handed to Core's loader (Core names no adapters/providers).</summary>
    public static SpecVocabulary Vocabulary { get; } = new(
        Adapter: new SpecOption(AdapterRegistry.KnownAdapters, "mediator", AdapterRegistry.RetiredAdapters),
        Persistence: new SpecOption(PersistenceRegistry.KnownProviders, "in-memory"),
        Framework: new SpecOption(TargetFrameworks.Supported, TargetFrameworks.Default),
        SolutionFormat: new SpecOption(SolutionFiles.KnownFormats, "slnx"));

    public sealed record Options(string SpecPath, string? OutputDirectory, bool AllowRemovals, bool Format)
    {
        /// <summary>Stop when a pack differs from .architect/packs.lock (CI).</summary>
        public bool Locked { get; init; }
    }

    /// <summary>What `apply` would do with a spec, decided without writing anything.</summary>
    public sealed record Assessment
    {
        public required string SpecPath { get; init; }

        /// <summary><c>create</c> (new solution), <c>update</c> (existing one), or <c>none</c> (stopped before deciding).</summary>
        public string Action { get; init; } = "none";

        public int ExitCode { get; init; } = ExitCodes.Ok;

        /// <summary>One-line summary of why it stopped (null when it can go ahead).</summary>
        public string? Heading { get; init; }

        public IReadOnlyList<SpecDiagnostic> Errors { get; init; } = Array.Empty<SpecDiagnostic>();

        /// <summary>Types and rules that may not compile (<see cref="SpecWarnings"/>). They never stop anything.</summary>
        public IReadOnlyList<SpecDiagnostic> Warnings { get; init; } = Array.Empty<SpecDiagnostic>();

        public string? Root { get; init; }

        public SolutionSpec? Spec { get; init; }

        public ArchitectModel? Current { get; init; }

        public ArchitectModel? Desired { get; init; }

        public SpecDiff? Diff { get; init; }

        public bool AllowRemovals { get; init; }

        /// <summary>The packs the spec lists, loaded and layered; <see cref="PackSet.None"/> when it lists none.</summary>
        public PackSet Packs { get; init; } = PackSet.None;

        /// <summary>How the packs differ from .architect/packs.lock: added, changed, removed. Empty when they match.</summary>
        public IReadOnlyList<PackChange> PackChanges { get; init; } = Array.Empty<PackChange>();

        public bool CanProceed => ExitCode == ExitCodes.Ok;

        public string SpecFileName => Path.GetFileName(SpecPath);
    }

    /// <summary>What `apply` did: the assessment plus what generation wrote.</summary>
    public sealed record ApplyResult(Assessment Assessment, int ExitCode, IReadOnlyList<SpecDiagnostic> Errors, string? Heading)
    {
        public int FileCount { get; init; }

        public IReadOnlyList<PrunedFile> Pruned { get; init; } = Array.Empty<PrunedFile>();

        public IReadOnlyList<string> StaleRegions { get; init; } = Array.Empty<string>();

        public IReadOnlyList<BackedUpFile> OverwrittenEdits { get; init; } = Array.Empty<BackedUpFile>();

        public IReadOnlyList<string> Leftovers { get; init; } = Array.Empty<string>();

        public IReadOnlyList<MovedFile> Moved { get; init; } = Array.Empty<MovedFile>();

        public MigrationResult? Migration { get; init; }

        /// <summary>How the packs differ from the lock, with the files each one shapes (filled in once rendered).</summary>
        public IReadOnlyList<PackChange> PackChanges { get; init; } = Array.Empty<PackChange>();

        /// <summary>The assessment's warnings, plus what happened while running (a migration that couldn't be added).</summary>
        public IReadOnlyList<SpecDiagnostic> Warnings =>
            Migration?.Problem is null
                ? Assessment.Warnings
                : Assessment.Warnings.Append(new SpecDiagnostic(CliErrorCodes.MigrationNotAdded, Migration.Message)).ToList();
    }

    /// <summary>
    /// Loads the spec and decides what `apply` would do: create or update, what changes, and
    /// whether it must stop (invalid spec, fixed settings changed, removals without
    /// <paramref name="allowRemovals"/>, target folder taken, SDK missing). Writes nothing.
    /// </summary>
    public static Assessment Assess(string specPath, string? outputDirectory, bool allowRemovals, bool locked = false)
    {
        var fullPath = Path.GetFullPath(specPath);
        var assessment = new Assessment { SpecPath = fullPath, AllowRemovals = allowRemovals };
        if (!File.Exists(fullPath))
        {
            return assessment with
            {
                ExitCode = ExitCodes.InvalidSpec,
                Heading = $"Spec file '{specPath}' was not found.",
                Errors = new[] { new SpecDiagnostic(CliErrorCodes.SpecNotFound, $"Spec file '{specPath}' was not found.") },
            };
        }

        var loaded = SpecLoader.LoadFile(fullPath, Vocabulary);
        if (!loaded.Success)
        {
            return assessment with
            {
                ExitCode = ExitCodes.InvalidSpec,
                Heading = $"{Path.GetFileName(fullPath)} has errors:",
                Errors = loaded.Diagnostics,
            };
        }

        var spec = loaded.Spec!;
        var persistence = PersistenceRegistry.ParseProvider(spec.Persistence);
        var root = ResolveRoot(fullPath, spec, outputDirectory);
        var modelPath = Path.Combine(root, ".architect", "model.yaml");
        spec = WithApiVersion(spec, root);
        assessment = assessment with { Spec = spec, Root = root, Warnings = SpecWarnings.Check(spec, loaded.Source) };

        var packed = AssessPacks(assessment, spec, Path.GetDirectoryName(fullPath)!, root, locked);
        if (!packed.CanProceed)
        {
            return packed;
        }

        assessment = File.Exists(modelPath)
            ? AssessUpdate(packed, modelPath, spec, loaded.Source, persistence, allowRemovals)
            : AssessCreate(packed, spec, loaded.Source, persistence);
        if (assessment.Desired is { } desired)
        {
            desired.Packs = PackSet.ToModel(spec.Packs, Path.GetDirectoryName(fullPath)!, root);
        }

        return assessment;
    }

    /// <summary>
    /// Loads and layers the spec's packs and compares them with .architect/packs.lock (plan 020).
    /// Stops on a pack that can't be used, and with <paramref name="locked"/> on any difference from the lock.
    /// </summary>
    private static Assessment AssessPacks(Assessment assessment, SolutionSpec spec, string specDirectory, string root, bool locked)
    {
        var existingLock = PackLock.Load(root);
        var (packs, errors) = PackSet.Resolve(spec.Packs, specDirectory, root, existingLock);
        if (packs is null)
        {
            return assessment with
            {
                ExitCode = ExitCodes.InvalidSpec,
                Heading = "The spec's packs can't be used. Nothing was written:",
                Errors = errors.Select(e => new SpecDiagnostic(CliErrorCodes.PackInvalid, e, "spec.packs")).ToList(),
            };
        }

        var keyErrors = PackElements.Check(spec.ExtensionUses, packs.Catalog.Layers.Select(l => l.Pack).ToList());
        if (keyErrors.Count > 0)
        {
            return assessment with
            {
                ExitCode = ExitCodes.InvalidSpec,
                Heading = "The spec's pack keys aren't right. Nothing was written:",
                Errors = keyErrors,
            };
        }

        IReadOnlyList<PackChange> changes = !packs.HasPacks && existingLock is null
            ? Array.Empty<PackChange>()
            : PackChange.Compare(existingLock, packs.Entries).Where(c => existingLock is not null || c.Id != PackEngine.BuiltInPackId).ToList();
        assessment = assessment with { Packs = packs, PackChanges = changes };
        if (locked && changes.Count > 0)
        {
            return assessment with
            {
                ExitCode = ExitCodes.Refused,
                Heading = "--locked: the packs differ from .architect/packs.lock, so nothing was written. Run 'architect-luna packs update' to accept the change on purpose:",
                Errors = changes.Select(c => new SpecDiagnostic(CliErrorCodes.PacksNotLocked, c.Describe(), "spec.packs")).ToList(),
            };
        }

        return assessment;
    }

    /// <summary>Fills in, for each pack change, the files that pack shapes in <paramref name="files"/>.</summary>
    public static IReadOnlyList<PackChange> WithFiles(IReadOnlyList<PackChange> changes, IReadOnlyList<GeneratedFile> files) =>
        changes.Select(c => c with
        {
            Files = files.Where(f => f.Packs.Contains(c.Id, StringComparer.Ordinal)).Select(f => f.RelativePath).Distinct(StringComparer.Ordinal).ToList(),
        }).ToList();

    private static Assessment AssessCreate(Assessment assessment, SolutionSpec spec, SpecSource source, PersistenceProvider persistence)
    {
        assessment = assessment with { Action = "create" };
        if (Directory.Exists(assessment.Root))
        {
            var message = $"'{assessment.Root}' already exists but isn't an ArchitectLuna solution (no .architect/model.yaml). Pick another --output folder or remove it.";
            return assessment with
            {
                ExitCode = ExitCodes.Refused,
                Heading = message,
                Errors = new[] { new SpecDiagnostic(CliErrorCodes.TargetExists, message) },
            };
        }

        var built = SpecModelBuilder.Build(spec, persistence);
        if (!built.Success)
        {
            return assessment with
            {
                ExitCode = ExitCodes.InvalidSpec,
                Heading = "The spec describes a model that isn't valid:",
                Errors = SpecModelErrors.Locate(built.Errors, spec, source),
            };
        }

        var empty = new ArchitectModel
        {
            SolutionName = built.Model!.SolutionName,
            Namespace = built.Model.Namespace,
            Adapter = built.Model.Adapter,
            Database = built.Model.Database,
            ApiVersion = built.Model.ApiVersion,
            Features = new List<FeatureModel>(),
        };
        built.Model.Database.MigrationsProject = InfrastructureFiles.NeedsConnectionString(persistence);
        assessment = assessment with { Desired = built.Model, Diff = SpecDiff.Compare(empty, built.Model) };

        if (TargetFrameworks.MissingSdkError(spec.Framework) is { } missingSdk)
        {
            return assessment with
            {
                ExitCode = ExitCodes.Failed,
                Heading = missingSdk,
                Errors = new[] { new SpecDiagnostic(CliErrorCodes.SdkMissing, missingSdk, "spec.framework") },
            };
        }

        return assessment;
    }

    private static Assessment AssessUpdate(Assessment assessment, string modelPath, SolutionSpec spec, SpecSource source, PersistenceProvider persistence, bool allowRemovals)
    {
        var root = assessment.Root!;
        var current = ModelSerializer.Load(modelPath);
        assessment = assessment with { Action = "update", Current = current };
        if (AdapterRegistry.RetiredMessage(current.Adapter) is { } retired)
        {
            return assessment with
            {
                ExitCode = ExitCodes.Refused,
                Heading = retired,
                Errors = new[] { new SpecDiagnostic(CliErrorCodes.RetiredAdapter, retired) },
            };
        }

        var conflicts = ScaffoldConflicts(root, current, spec, persistence);
        if (conflicts.Count > 0)
        {
            return assessment with
            {
                ExitCode = ExitCodes.Refused,
                Heading = "The spec changes settings that are fixed once a solution is scaffolded (changing them needs a new solution):",
                Errors = conflicts.Select(c => new SpecDiagnostic(CliErrorCodes.FixedSettingChanged, c, "spec." + c[..c.IndexOf(':')])).ToList(),
            };
        }

        var built = SpecModelBuilder.Build(spec, persistence, current.SchemaVersion);
        if (!built.Success)
        {
            return assessment with
            {
                ExitCode = ExitCodes.InvalidSpec,
                Heading = "The spec describes a model that isn't valid:",
                Errors = SpecModelErrors.Locate(built.Errors, spec, source),
            };
        }

        built.Model!.Database.MigrationsProject = current.Database.MigrationsProject;
        var diff = SpecDiff.Compare(current, built.Model);
        assessment = assessment with { Desired = built.Model, Diff = diff };
        if (diff.RenameErrors.Count > 0)
        {
            return assessment with
            {
                ExitCode = ExitCodes.InvalidSpec,
                Heading = "The spec describes a model that isn't valid:",
                Errors = SpecModelErrors.Locate(diff.RenameErrors, spec, source),
            };
        }

        if (MigrationsFiles.IsEfCore(persistence) && !built.Model.Database.MigrationsProject && Tables(current) != Tables(built.Model))
        {
            assessment = assessment with
            {
                Warnings = assessment.Warnings.Append(new SpecDiagnostic(
                    CliErrorCodes.DatabaseNeedsUpdate,
                    "the entities change, but this solution has no Migrations project, so nothing updates its existing tables, and the API won't start on outdated ones. Add an EF Core migration of your own, or drop a development database so that it is created again.")).ToList(),
            };
        }

        if (MigrationsFiles.IsEfCore(persistence))
        {
            assessment = assessment with { Warnings = assessment.Warnings.Concat(ExistingRowsWarnings(current, built.Model)).Concat(ColumnSizeWarnings(current, built.Model)).ToList() };
        }

        if (current.Database.MigrationsProject && EfMigrations.Pending(root) is { } pending)
        {
            assessment = assessment with
            {
                Warnings = assessment.Warnings.Append(new SpecDiagnostic(
                    CliErrorCodes.MigrationPending,
                    $"an earlier apply couldn't add the EF Core migration '{pending}' (usually because the solution didn't build), so the database is behind the code. This apply tries again.")).ToList(),
            };
        }

        if (diff.Removed.Count > 0 && !allowRemovals)
        {
            return assessment with
            {
                ExitCode = ExitCodes.Refused,
                Heading = "The spec removes these, which deletes their generated code. Nothing was changed. If you go ahead, files with hand-edited code are copied to .architect/removed/ first:",
                Errors = diff.Removed.Select(r => new SpecDiagnostic(CliErrorCodes.RemovalNeedsFlag, RemovalMessage(r, current))).ToList(),
            };
        }

        return assessment;
    }

    /// <summary>What decides the database's tables, as text to compare: entities, their behaviours and columns, but not validation rules.</summary>
    private static string Tables(ArchitectModel model) =>
        string.Join('\n', model.Features.SelectMany(f => f.Entities).OrderBy(e => e.Name, StringComparer.Ordinal).Select(e =>
            $"{e.Name} {string.Join(',', EntityBehaviours.Of(e).Select(b => b.Name))} {string.Join(',', e.Fields.OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => $"{f.Name}:{f.Type}:{f.Unique}:{f.References}:{ColumnSizes.MaxLength(f)}"))}"));

    /// <summary>What goes with one <see cref="SpecDiff.Removed"/> entry (<c>field Orders.Order.Total</c>), what happens to its data, and how to allow it.</summary>
    private static string RemovalMessage(string removed, ArchitectModel current)
    {
        var kind = removed[..removed.IndexOf(' ')];
        var code = kind switch
        {
            "field" => "takes it out of the entity, its requests, responses and validation",
            "entity" => "deletes its class, create/read/update/delete operations and endpoints",
            "feature" => "deletes all its entities, commands, queries and endpoints",
            _ => "deletes its handler and endpoint",
        };
        var storesData = kind switch
        {
            "field" or "entity" => true,
            "feature" => current.Features.Any(f => f.Entities.Count > 0 && removed.EndsWith(f.Module is null ? $" {f.Name}" : $" {f.Module}/{f.Name}", StringComparison.Ordinal)),
            _ => false,
        };
        var data = (storesData, current.Persistence, kind) switch
        {
            (false, _, _) or (_, PersistenceProvider.None, _) => "No stored data is affected.",
            (_, PersistenceProvider.InMemory, _) => "Its data is only in memory, so it is gone when the app restarts.",
            (_, PersistenceProvider.Marten, "field") => "Stored documents keep the old value until each is next saved, and then lose it.",
            (_, PersistenceProvider.Marten, _) => "Its documents stay in the database, unused, until you drop their table.",
            (_, _, "field") when current.Database.MigrationsProject => "apply adds a migration that drops its column WITH ITS DATA; the database changes when you run the Migrations project.",
            _ when current.Database.MigrationsProject => "apply adds a migration that drops its table WITH ITS ROWS; the database changes when you run the Migrations project.",
            (_, _, "field") => "Its column and data stay in the database until a migration drops them; until then, a column that can't be null makes new rows fail.",
            _ => "Its table and rows stay in the database until a migration drops them.",
        };
        return $"{removed} is no longer in the spec. Removing it {code}. {data} To allow it: --allow-removals (CLI) or allowRemovals: true (MCP).";
    }

    /// <summary>Assesses, then (if nothing stops it) scaffolds/saves/generates.</summary>
    public static ApplyResult Apply(Options options)
    {
        var assessment = Assess(options.SpecPath, options.OutputDirectory, options.AllowRemovals, options.Locked);
        if (!assessment.CanProceed)
        {
            return new ApplyResult(assessment, assessment.ExitCode, assessment.Errors, assessment.Heading);
        }

        var root = assessment.Root!;
        var spec = assessment.Spec!;
        var model = assessment.Desired!;
        var modelPath = Path.Combine(root, ".architect", "model.yaml");

        // Render every file in memory first (story 13.1): a failing template, or two templates writing
        // one path, stops apply here, before the solution is scaffolded or any file is written.
        IReadOnlyList<GeneratedFile> rendered;
        try
        {
            rendered = GenerationRunner.Produce(model, assessment.Packs);
        }
        catch (ArchitectLuna.Templates.TemplateRenderException ex)
        {
            var heading = "A template failed, so nothing was written:";
            return new ApplyResult(assessment, ExitCodes.Failed, new[] { new SpecDiagnostic(CliErrorCodes.TemplateFailed, ex.Message) }, heading);
        }

        var packChanges = WithFiles(assessment.PackChanges, rendered);
        try
        {
            if (assessment.Action == "create")
            {
                Timings.Step("scaffold (new solution, projects, packages)", () =>
                    SolutionScaffolder.Scaffold(
                        Path.GetDirectoryName(root)!,
                        spec.Solution,
                        spec.Adapter,
                        spec.Persistence,
                        model.Layout!.Value,
                        model.ApiStyle,
                        format: false,
                        applyMode: model.Database.ApplyMode,
                        targetFramework: spec.Framework,
                        solutionFormat: SolutionFiles.Parse(spec.SolutionFormat)));
            }

            ModelSerializer.Save(modelPath, model);
            var outcome = GenerationRunner.Run(
                root,
                modelPath,
                new GenerationRunner.Options(options.Format, PruneStaleFiles: assessment.Action == "update" && options.AllowRemovals, PruneUneditedFiles: assessment.Action == "update", Packs: assessment.Packs));
            if (!outcome.Success)
            {
                var message = "Generation failed; see the messages above.";
                return new ApplyResult(assessment, ExitCodes.Failed, new[] { new SpecDiagnostic(CliErrorCodes.GenerationFailed, message) }, message);
            }

            if (assessment.Packs.HasPacks || PackLock.Load(root) is not null)
            {
                assessment.Packs.ToLock().Save(root);
            }

            return new ApplyResult(assessment, ExitCodes.Ok, Array.Empty<SpecDiagnostic>(), null)
            {
                PackChanges = packChanges,
                FileCount = outcome.FileCount,
                Pruned = outcome.Pruned,
                StaleRegions = outcome.StaleRegions,
                OverwrittenEdits = outcome.OverwrittenEdits,
                Leftovers = outcome.Leftovers,
                Moved = outcome.Moved,
                Migration = outcome.Migration,
            };
        }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException or IOException)
        {
            var message = $"apply stopped while building the solution: {ex.Message}";
            return new ApplyResult(assessment, ExitCodes.Failed, new[] { new SpecDiagnostic(CliErrorCodes.DotnetFailed, message) }, "apply failed:");
        }
    }

    /// <summary>
    /// A column that becomes required on a table that may already have rows: a new required field, or an
    /// optional one made required. Without a <c>default</c>, the migration fills existing rows with a value
    /// nobody chose ('' or 0), which the field's own rules may reject; a required link fails the migration
    /// outright when the table has rows (docs/plans/017, gap 4).
    /// </summary>
    internal static IEnumerable<SpecDiagnostic> ExistingRowsWarnings(ArchitectModel current, ArchitectModel desired)
    {
        foreach (var (feature, entity, old) in ExistingEntities(current, desired))
        {
            foreach (var field in entity.Fields.Where(f => !f.Type.TrimEnd().EndsWith('?') && f.Default is null))
            {
                var previous = Previous(old, field);
                var what = previous is null ? "is a new required field" : previous.Type.TrimEnd().EndsWith('?') ? "was optional and is now required" : null;
                if (what is null)
                {
                    continue;
                }

                var at = $"field {feature.Name}.{entity.Name}.{field.Name} {what}";
                yield return new SpecDiagnostic(CliErrorCodes.ExistingRowsFilled, field.References is not null
                    ? $"{at}: the migration fails if {entity.Name} already has rows, because no {field.References} has an empty id. Make it optional ({field.Type}?), fill it in your own code, then make it required."
                    : $"{at}: rows that already exist get {FilledValue(field)}{(previous is null ? string.Empty : " where it was empty")}. Give it a 'default:' for another value, or keep it optional.");
            }
        }
    }

    /// <summary>
    /// A string column that gets shorter: a maximum length where there was none, or a smaller one. A stored value
    /// that is longer makes the migration fail (PostgreSQL and SQL Server refuse to cut it), so say so before
    /// it happens (docs/plans/017, gap 14).
    /// </summary>
    internal static IEnumerable<SpecDiagnostic> ColumnSizeWarnings(ArchitectModel current, ArchitectModel desired)
    {
        foreach (var (feature, entity, old) in ExistingEntities(current, desired))
        {
            foreach (var field in entity.Fields)
            {
                var previous = Previous(old, field);
                if (previous is null || ColumnSizes.MaxLength(field) is not { } size)
                {
                    continue;
                }

                var before = ColumnSizes.MaxLength(previous);
                if (before is null || before > size)
                {
                    yield return new SpecDiagnostic(CliErrorCodes.ColumnShortened,
                        $"field {feature.Name}.{entity.Name}.{field.Name} {(before is null ? $"gets a maximum length of {size}" : $"goes from a maximum length of {before} to {size}")}: "
                        + $"the migration sizes its column to {size} and fails if a stored value is longer{(before is null ? " (values saved before the rule existed may be)" : string.Empty)}. "
                        + "Shorten those values first, or keep the longer limit.");
                }
            }
        }
    }

    /// <summary>The entities of <paramref name="desired"/> that <paramref name="current"/> already has, with the old one; a renamed one goes by its renamedFrom.</summary>
    private static IEnumerable<(FeatureModel Feature, EntityModel Entity, EntityModel Old)> ExistingEntities(ArchitectModel current, ArchitectModel desired)
    {
        var before = current.Features.SelectMany(f => f.Entities).ToDictionary(e => e.Name, StringComparer.Ordinal);
        var renamedFrom = SpecDiff.EntityRenames(current, desired).ToDictionary(r => r.Value, r => r.Key, StringComparer.Ordinal);
        foreach (var feature in desired.Features)
        {
            foreach (var entity in feature.Entities)
            {
                if (before.TryGetValue(entity.Name, out var old)
                    || (renamedFrom.TryGetValue(entity.Name, out var from) && before.TryGetValue(from, out old)))
                {
                    yield return (feature, entity, old);
                }
            }
        }
    }

    /// <summary>The field as <paramref name="old"/> had it, by its renamedFrom when it was renamed; null for a new field.</summary>
    private static FieldModel? Previous(EntityModel old, FieldModel field) =>
        old.Fields.FirstOrDefault(o => o.Name == (field.RenamedFrom is { } from && old.Fields.All(o => o.Name != field.Name) ? from : field.Name));

    private static string FilledValue(FieldModel field) =>
        FieldDefaults.InitialValue(field) is { } initial ? initial
        : field.Type.Trim() switch
        {
            "string" => "'' (an empty string)",
            "bool" => "false",
            "Guid" => "an empty Guid",
            "DateTime" or "DateTimeOffset" or "DateOnly" => "0001-01-01",
            "TimeOnly" or "TimeSpan" => "midnight",
            _ => "0",
        };

    /// <summary>
    /// Fills in the API version when the spec doesn't set one: an existing solution keeps its own, so
    /// upgrading the tool never moves its routes; a new one gets the default.
    /// </summary>
    public static SolutionSpec WithApiVersion(SolutionSpec spec, string root)
    {
        var modelPath = Path.Combine(root, ".architect", "model.yaml");
        return spec.ApiVersion is not null
            ? spec
            : spec with { ApiVersion = File.Exists(modelPath) ? ModelSerializer.Load(modelPath).ApiVersion : SolutionSpec.DefaultApiVersion };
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

    [GeneratedRegex("<TargetFramework>([^<]+)</TargetFramework>")]
    private static partial Regex TargetFrameworkPattern();
}
