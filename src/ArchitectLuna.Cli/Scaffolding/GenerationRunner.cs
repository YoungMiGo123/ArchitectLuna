using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Packs;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Validation;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Templates;
using Spectre.Console;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// The single generation pipeline every command that produces or refreshes generated files runs
/// through: `generate`, `add field`, and `sync entity` all call <see cref="Run"/> so a field added
/// to an existing entity gets its dependent commands/queries/validators/mappings/handlers/
/// persistence config regenerated the exact same way a plain `generate` run would — there is no
/// separate "sync" code path to keep in step with this one (docs/requirements/003-improvements.md
/// §2.1, §7).
/// </summary>
public static class GenerationRunner
{
    /// <param name="Format">Run `dotnet format` over the solution afterwards.</param>
    /// <param name="PruneStaleFiles">
    /// Delete generated files this run no longer produces (see <see cref="ManifestPruner"/>),
    /// backing up hand-edited ones first. Only `apply --allow-removals` asks for this.
    /// </param>
    /// <param name="Packs">The packs to render with, already loaded (apply); null loads the ones the model lists.</param>
    public sealed record Options(bool Format, bool PruneStaleFiles = false, bool PruneUneditedFiles = false, PackSet? Packs = null);

    /// <summary>How many generated files are merged and written at once.</summary>
    internal static readonly int WriteParallelism = Math.Clamp(Environment.ProcessorCount, 2, 8);

    /// <summary>What a run did. <see cref="Success"/> is false when the model was invalid (nothing written).</summary>
    public sealed record Outcome(bool Success, int FileCount, IReadOnlyList<PrunedFile> Pruned)
    {
        /// <summary>Hand-edited regions kept although the generator's code for them changed (<c>path (region 'name')</c>).</summary>
        public IReadOnlyList<string> StaleRegions { get; init; } = Array.Empty<string>();

        /// <summary>Files no longer generated that were kept because they may be hand-edited.</summary>
        public IReadOnlyList<string> Leftovers { get; init; } = Array.Empty<string>();

        /// <summary>Files of a renamed entity whose hand-written code went to the file with the new name.</summary>
        public IReadOnlyList<MovedFile> Moved { get; init; } = Array.Empty<MovedFile>();

        /// <summary>The EF Core migration this run added, or why it couldn't; null when none was needed.</summary>
        public MigrationResult? Migration { get; init; }

        /// <summary>Files that were edited outside a protected region, and where each was copied before it was overwritten.</summary>
        public IReadOnlyList<BackedUpFile> OverwrittenEdits { get; init; } = Array.Empty<BackedUpFile>();
    }

    public static bool Run(string root, string modelPath, bool format) =>
        Run(root, modelPath, new Options(format)).Success;

    public static Outcome Run(string root, string modelPath, Options options)
    {
        var manifestPath = Path.Combine(root, ".architect", "manifest.json");

        var model = ModelSerializer.Load(modelPath);
        if (AdapterRegistry.RetiredMessage(model.Adapter) is { } retired)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{retired}[/]");
            return new Outcome(false, 0, Array.Empty<PrunedFile>());
        }

        var validation = ModelValidator.Validate(model);
        if (!validation.IsValid)
        {
            AnsiConsole.MarkupLine("[red]model.yaml is invalid:[/]");
            foreach (var error in validation.Errors)
            {
                AnsiConsole.MarkupLineInterpolated($"  [red]- {error}[/]");
            }

            return new Outcome(false, 0, Array.Empty<PrunedFile>());
        }

        var packs = options.Packs;
        if (packs is null)
        {
            (packs, var packErrors) = PackSet.ForModel(model, root);
            if (packs is null)
            {
                AnsiConsole.MarkupLine("[red]The packs in model.yaml can't be used:[/]");
                foreach (var error in packErrors)
                {
                    AnsiConsole.MarkupLineInterpolated($"  [red]- {error}[/]");
                }

                return new Outcome(false, 0, Array.Empty<PrunedFile>());
            }
        }

        var manifest = ManifestStore.Load(manifestPath);

        var fileCount = 0;
        var produced = new HashSet<string>(StringComparer.Ordinal);
        var staleRegions = new List<string>();

        // Render everything first (in memory), then merge and write it all in one parallel pass. A
        // template that fails stops the run here, before anything is written (story 13.1).
        var renderTimer = System.Diagnostics.Stopwatch.StartNew();
        IReadOnlyList<GeneratedFile> files;
        try
        {
            files = Produce(model, packs);
        }
        catch (TemplateRenderException ex)
        {
            AnsiConsole.MarkupLine("[red]Nothing was written: a template failed.[/]");
            AnsiConsole.MarkupLineInterpolated($"  [red]- {ex.Message}[/]");
            return new Outcome(false, 0, Array.Empty<PrunedFile>());
        }

        Timings.Report($"render {files.Count} file(s)", renderTimer.Elapsed);

        // A pack's 'ownership: once' file is the team's as soon as it exists: still planned (so it is
        // never pruned), but not written again.
        var keptAsTheirs = files.Where(f => f.WriteOnce && File.Exists(Path.Combine(root, f.RelativePath.Replace('/', Path.DirectorySeparatorChar)))).ToList();
        foreach (var file in keptAsTheirs)
        {
            produced.Add(file.RelativePath);
        }

        files = files.Except(keptAsTheirs).ToList();

        var schemaBefore = EfMigrations.ReadSchemaFiles(root, model);

        // A renamed entity's files get new names: carry hand-written code to them before they are written.
        var moved = RenamedFiles.Move(root, manifest, files.Select(f => f.RelativePath).ToHashSet(StringComparer.Ordinal), EfMigrations.EntityRenames(model), EntityNames(model));
        var overwritten = HandEdits.FindOverwritten(root, files, manifest)
            .Select(path => new BackedUpFile(path, HandEdits.BackUp(root, HandEdits.OverwrittenFolder, path)))
            .ToList();

        var writeTimer = System.Diagnostics.Stopwatch.StartNew();
        foreach (var (file, stale) in FileWriter.WriteAll(root, files, manifest, WriteParallelism))
        {
            foreach (var region in stale)
            {
                staleRegions.Add($"{file.RelativePath} (region '{region}')");
            }

            fileCount++;
            produced.Add(file.RelativePath);
        }

        Timings.Report($"write {files.Count} file(s), up to {WriteParallelism} at a time", writeTimer.Elapsed);

        IReadOnlyList<PrunedFile> pruned = options.PruneStaleFiles || options.PruneUneditedFiles
            ? ManifestPruner.Prune(root, manifest, produced, onlyUnedited: !options.PruneStaleFiles)
            : Array.Empty<PrunedFile>();
        var leftovers = options.PruneUneditedFiles ? ManifestPruner.FindStale(manifest, produced) : Array.Empty<string>();

        HandEdits.RecordFiles(root, produced, manifest);
        ManifestStore.Save(manifestPath, manifest);

        foreach (var project in PackPackages.Apply(root, ContextFor(model), packs.Catalog))
        {
            AnsiConsole.MarkupLineInterpolated($"[green]Updated the packs' packages in {project}.[/]");
        }

        if (overwritten.Count > 0)
        {
            AnsiConsole.MarkupLineInterpolated($"[yellow]Overwrote hand edits outside protected regions in {overwritten.Count} file(s). A copy of each was kept:[/]");
            foreach (var file in overwritten)
            {
                AnsiConsole.MarkupLineInterpolated($"  [yellow]- {file.RelativePath} -> {file.BackupPath}[/]");
            }
        }

        if (pruned.Count > 0)
        {
            AnsiConsole.MarkupLineInterpolated($"[yellow]Removed {pruned.Count} generated file(s) that are no longer in the model.[/]");
            foreach (var file in pruned.Where(f => f.BackupPath is not null))
            {
                AnsiConsole.MarkupLineInterpolated($"  [yellow]- {file.RelativePath} had hand-edited code; a copy was kept at {file.BackupPath}.[/]");
            }
        }

        if (moved.Count > 0)
        {
            AnsiConsole.MarkupLineInterpolated($"[yellow]Moved hand-written code of {moved.Count} file(s) of a renamed entity to the file with the new name, with the entity's name changed in it. Check it (a copy of each old file was kept):[/]");
            foreach (var file in moved)
            {
                AnsiConsole.MarkupLineInterpolated($"  [yellow]- {file.From} -> {file.To} (copy: {file.BackupPath})[/]");
            }
        }

        foreach (var path in leftovers)
        {
            AnsiConsole.MarkupLineInterpolated($"[yellow]Warning: {path} is no longer generated, but may hold code of yours, so it was kept and is still in use. Delete it if you don't need it.[/]");
        }

        if (staleRegions.Count > 0)
        {
            AnsiConsole.MarkupLine("[yellow]Warning: these hand-edited regions were kept, but the generator's own code for them has changed since you edited them (for example a new field that your custom code doesn't handle yet). Review and merge by hand:[/]");
            foreach (var region in staleRegions)
            {
                AnsiConsole.MarkupLineInterpolated($"  [yellow]- {region}[/]");
            }
        }

        if (options.Format)
        {
            SolutionScaffolder.TryRunDotnetFormat(root, model.SolutionName);
            HandEdits.RecordFiles(root, produced, manifest);
            ManifestStore.Save(manifestPath, manifest);
        }

        var migration = EfMigrations.AddIfNeeded(root, model, schemaBefore);
        if (migration is not null)
        {
            AnsiConsole.MarkupLineInterpolated(migration.Problem is null
                ? (FormattableString)$"[{(migration.LosesData ? "yellow" : "green")}]{migration.Message}[/]"
                : $"[yellow]Warning: {migration.Message}[/]");
        }

        if (model.Database.ApplyMode == DatabaseApplyMode.OnGenerate)
        {
            TryApplyOnGenerate(root, model, ContextFor(model));
        }

        AnsiConsole.MarkupLineInterpolated($"[green]Generated {fileCount} file(s) using the '{model.Adapter}' adapter (persistence: {model.Persistence}).[/]");
        return new Outcome(true, fileCount, pruned) { StaleRegions = staleRegions, OverwrittenEdits = overwritten, Leftovers = leftovers, Moved = moved, Migration = migration };
    }

    /// <summary>Every entity's name, so a rename leaves alone another entity whose name contains the renamed one.</summary>
    internal static IReadOnlyCollection<string> EntityNames(ArchitectModel model) =>
        model.Features.SelectMany(f => f.Entities).Select(e => e.Name).ToList();

    /// <summary>
    /// Every file a (valid) model generates, in generation order, without touching disk: enums, entity
    /// persistence, commands and queries per feature, then solution-wide persistence. <see cref="Run"/>
    /// writes these; `plan` compares them with what is on disk.
    /// </summary>
    /// <param name="packs">The packs to render with; null for the built-in templates only.</param>
    /// <exception cref="TemplateRenderException">A template failed, or two templates write one path. Nothing has been written.</exception>
    public static IReadOnlyList<GeneratedFile> Produce(ArchitectModel model, PackSet? packs = null)
    {
        var catalog = (packs ?? PackSet.None).Catalog;
        var persistence = PersistenceRegistry.Resolve(model.Persistence);
        var adapter = AdapterRegistry.Resolve(model.Adapter, persistence, catalog);
        var generationContext = ContextFor(model);
        var files = new List<GeneratedFile>(EnumTypes.Files(generationContext, model));
        if (files.Count > 0)
        {
            model = EnumTypes.Resolve(model, generationContext.EnumNamespace);
            generationContext = ContextFor(model) with { EnumUsings = new[] { generationContext.EnumNamespace } };
        }

        var allEntities = new List<EntityReference>();
        catalog.Bind(model, generationContext, SolutionVariables(model));

        foreach (var feature in model.Features)
        {
            foreach (var entity in feature.Entities)
            {
                allEntities.Add(new EntityReference(feature, entity));
                files.AddRange(persistence.GenerateEntityPersistence(generationContext, feature, entity));
            }

            foreach (var command in feature.Commands)
            {
                using var scope = catalog.Within(feature, command);
                files.AddRange(Naming($"command {command.Name} in feature {feature.Name}", () => adapter.GenerateCommand(generationContext, feature, command, model.ApiStyle)));
            }

            foreach (var query in feature.Queries)
            {
                using var scope = catalog.Within(feature, query);
                files.AddRange(Naming($"query {query.Name} in feature {feature.Name}", () => adapter.GenerateQuery(generationContext, feature, query, model.ApiStyle)));
            }

            if (model.ApiStyle == ApiStyle.Controllers)
            {
                using var scope = catalog.Within(feature);
                files.AddRange(Naming($"the controllers of feature {feature.Name}", () => adapter.GenerateControllers(generationContext, feature)));
            }
        }

        files.AddRange(persistence.GenerateSolutionPersistence(generationContext, allEntities, model.Database.ApplyMode));
        if (!catalog.HasPacks)
        {
            return files;
        }

        for (var i = 0; i < files.Count; i++)
        {
            if (catalog.PacksOf(files[i].Content) is { Count: > 0 } shapedBy)
            {
                files[i] = files[i] with { Packs = shapedBy };
            }
        }

        var added = catalog.RenderAddedFiles(model, generationContext, SolutionVariables(model)).ToList();
        if (catalog.RenderRegistrations(generationContext) is { } registrations)
        {
            added.Add(registrations);
        }

        var builtIn = files.Select(f => f.RelativePath).ToHashSet(StringComparer.Ordinal);
        var addedBy = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in added)
        {
            var pack = file.Packs[0];
            if (builtIn.Contains(file.RelativePath))
            {
                throw new TemplateRenderException($"{pack} adds {file.RelativePath}, which the built-in templates already write. Override the built-in template instead, or pick another output path.");
            }

            if (addedBy.TryGetValue(file.RelativePath, out var first))
            {
                throw new TemplateRenderException($"{file.RelativePath} is written by two templates ({first} and {pack}). Give each its own output path, or override the first template.");
            }

            addedBy[file.RelativePath] = pack;
        }

        files.AddRange(added);
        return files;
    }

    /// <summary>Runs one element's generation; a template that fails says which element it was rendering (story 13.1).</summary>
    private static IReadOnlyList<GeneratedFile> Naming(string element, Func<IReadOnlyList<GeneratedFile>> generate)
    {
        try
        {
            return generate();
        }
        catch (TemplateRenderException ex)
        {
            throw new TemplateRenderException($"{ex.Message} (while generating {element})", ex);
        }
    }

    /// <summary>The solution settings pack templates see as <c>solution.*</c>, named as the spec names them.</summary>
    public static IReadOnlyDictionary<string, object?> SolutionVariables(ArchitectModel model) => new Dictionary<string, object?>(StringComparer.Ordinal)
    {
        ["name"] = model.SolutionName,
        ["namespace"] = model.Namespace,
        ["adapter"] = model.Adapter,
        ["persistence"] = SpecApplier.PersistenceName(model.Persistence),
        ["architecture"] = ArchitectLuna.Core.Spec.SpecModelBuilder.ToSpecValue(model.Layout),
        ["api_style"] = ArchitectLuna.Core.Spec.SpecModelBuilder.ToSpecValue(model.ApiStyle),
        ["api_version"] = model.ApiVersion,
    };

    public static GenerationContext ContextFor(ArchitectModel model)
    {
        var context = (model.Layout == SolutionLayout.CleanArchitecture
            ? GenerationContext.ForCleanArchitecture(
                model.Namespace,
                $"src/{model.SolutionName}.Api",
                $"src/{model.SolutionName}.Application",
                $"src/{model.SolutionName}.Domain",
                $"src/{model.SolutionName}.Infrastructure")
            : GenerationContext.ForVerticalSlice(model.Namespace, $"src/{model.SolutionName}.Api"));
        return context with
        {
            MessagingIntegration = MessagingIntegration.Applies(model.Adapter, model.Persistence),
            ApiVersion = model.ApiVersion,
            MigrationsProjectRoot = model.Database.MigrationsProject ? MigrationsFiles.ProjectRoot(model.SolutionName) : null,
            Entities = model.Features.SelectMany(f => f.Entities.Select(e => new EntityReference(f, e))).ToList(),
            Features = model.Features,
            EntityTypeNamespace = model.Persistence switch
            {
                PersistenceProvider.None => null,
                PersistenceProvider.Marten => $"{context.Domain.RootNamespace}.Documents",
                _ => $"{context.Domain.RootNamespace}.Entities",
            },
        };
    }

    /// <summary>
    /// docs/requirements/003-improvements.md §9.1: `on-generate` applies database changes as part
    /// of `generate` — best-effort only, since a local database may not be reachable and that must
    /// not fail generation. EF Core runs `dotnet ef database update` (requires the `dotnet-ef`
    /// tool and at least one migration to already exist); Marten has no CLI-side migration step —
    /// its schema is applied lazily by the store itself, so `on-generate` behaves like `manual`
    /// until the app actually runs (see <see cref="ArchitectLuna.Core.Generation.IPersistenceGenerator.GenerateSolutionPersistence"/>
    /// for the `on-startup` case, which registers a startup schema initializer that does apply it).
    /// </summary>
    private static void TryApplyOnGenerate(string root, ArchitectModel model, GenerationContext generationContext)
    {
        if (generationContext.MigrationsProjectRoot is { } migrations)
        {
            try
            {
                SolutionScaffolder.RunDotnet(root, "run", "--project", migrations);
                AnsiConsole.MarkupLineInterpolated($"[green]Applied database changes ({migrations}).[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLineInterpolated($"[yellow]Warning: could not apply database changes automatically: {ex.Message}[/]");
            }

            return;
        }

        if (model.Persistence is not (PersistenceProvider.EfCorePostgres or PersistenceProvider.EfCoreSqlServer))
        {
            return;
        }

        try
        {
            SolutionScaffolder.RunDotnet(
                root,
                "ef", "database", "update",
                "--project", generationContext.Infrastructure.ProjectRoot.Replace('/', Path.DirectorySeparatorChar),
                "--startup-project", generationContext.Api.ProjectRoot.Replace('/', Path.DirectorySeparatorChar));
            AnsiConsole.MarkupLine("[green]Applied database changes ('dotnet ef database update').[/]");
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLineInterpolated($"[yellow]Warning: could not apply database changes automatically: {ex.Message}[/]");
        }
    }
}
