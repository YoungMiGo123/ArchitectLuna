using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Validation;
using ArchitectLuna.Core.Yaml;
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
    public static bool Run(string root, string modelPath, bool format)
    {
        var manifestPath = Path.Combine(root, ".architect", "manifest.json");

        var model = ModelSerializer.Load(modelPath);
        var validation = ModelValidator.Validate(model);
        if (!validation.IsValid)
        {
            AnsiConsole.MarkupLine("[red]model.yaml is invalid:[/]");
            foreach (var error in validation.Errors)
            {
                AnsiConsole.MarkupLineInterpolated($"  [red]- {error}[/]");
            }

            return false;
        }

        var persistence = PersistenceRegistry.Resolve(model.Persistence);
        var adapter = AdapterRegistry.Resolve(model.Adapter, persistence);
        var generationContext = model.Layout == SolutionLayout.CleanArchitecture
            ? GenerationContext.ForCleanArchitecture(
                model.Namespace,
                $"src/{model.SolutionName}.Api",
                $"src/{model.SolutionName}.Application",
                $"src/{model.SolutionName}.Domain",
                $"src/{model.SolutionName}.Infrastructure")
            : GenerationContext.ForVerticalSlice(model.Namespace, $"src/{model.SolutionName}.Api");
        var manifest = ManifestStore.Load(manifestPath);

        var fileCount = 0;
        var staleRegions = new List<string>();
        var allEntities = new List<EntityReference>();

        void Write(GeneratedFile file)
        {
            foreach (var region in FileWriter.Write(root, file, manifest))
            {
                staleRegions.Add($"{file.RelativePath} (region '{region}')");
            }

            fileCount++;
        }

        foreach (var feature in model.Features)
        {
            foreach (var entity in feature.Entities)
            {
                allEntities.Add(new EntityReference(feature, entity));
                foreach (var file in persistence.GenerateEntityPersistence(generationContext, feature, entity))
                {
                    Write(file);
                }
            }

            foreach (var command in feature.Commands)
            {
                foreach (var file in adapter.GenerateCommand(generationContext, feature, command, model.ApiStyle))
                {
                    Write(file);
                }
            }

            foreach (var query in feature.Queries)
            {
                foreach (var file in adapter.GenerateQuery(generationContext, feature, query, model.ApiStyle))
                {
                    Write(file);
                }
            }
        }

        foreach (var file in persistence.GenerateSolutionPersistence(generationContext, allEntities, model.Database.ApplyMode))
        {
            Write(file);
        }

        ManifestStore.Save(manifestPath, manifest);

        if (staleRegions.Count > 0)
        {
            AnsiConsole.MarkupLine("[yellow]Warning: these hand-edited regions were kept, but the generator's own code for them has changed since you edited them (for example a new field that your custom code doesn't handle yet). Review and merge by hand:[/]");
            foreach (var region in staleRegions)
            {
                AnsiConsole.MarkupLineInterpolated($"  [yellow]- {region}[/]");
            }
        }

        if (format)
        {
            SolutionScaffolder.TryRunDotnetFormat(root, model.SolutionName);
        }

        if (model.Database.ApplyMode == DatabaseApplyMode.OnGenerate)
        {
            TryApplyOnGenerate(root, model, generationContext);
        }

        AnsiConsole.MarkupLineInterpolated($"[green]Generated {fileCount} file(s) using the '{model.Adapter}' adapter (persistence: {model.Persistence}).[/]");
        return true;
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
