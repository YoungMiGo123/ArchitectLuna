using System.Text.Json.Nodes;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Spec;
using Spectre.Console;

namespace ArchitectLuna.Cli.Output;

/// <summary>
/// Turns validate/plan/apply results into the two forms the CLI prints: readable lines for people
/// and one JSON document for agents (`--json`). Both come from the same result objects, so the two
/// surfaces can't say different things.
/// </summary>
public static class SpecReports
{
    // ---------- shared pieces ----------

    public static JsonObject Settings(SolutionSpec spec) => new()
    {
        ["solution"] = spec.Solution,
        ["adapter"] = spec.Adapter,
        ["persistence"] = spec.Persistence,
        ["architecture"] = spec.Architecture,
        ["apiStyle"] = spec.ApiStyle,
        ["apiVersion"] = spec.ApiVersion is 0 ? "none" : spec.ApiVersion ?? SolutionSpec.DefaultApiVersion,
        ["framework"] = spec.Framework,
        ["solutionFormat"] = spec.SolutionFormat,
        ["databaseApplyMode"] = spec.DatabaseApplyMode,
    };

    public static string SettingsLine(SolutionSpec spec) =>
        $"adapter {spec.Adapter}, persistence {spec.Persistence}, {spec.Architecture}, {spec.ApiStyle}, API version {(spec.ApiVersion is 0 ? "none" : spec.ApiVersion ?? SolutionSpec.DefaultApiVersion)}, {spec.Framework}, {spec.SolutionFormat}, database applyMode {spec.DatabaseApplyMode}";

    public static JsonArray Endpoints(IEnumerable<EndpointInfo> endpoints) => new(endpoints.Select(e => (JsonNode)new JsonObject
    {
        ["method"] = e.Method,
        ["route"] = e.Route,
        ["feature"] = e.Feature,
        ["operation"] = e.Operation,
        ["kind"] = e.Kind,
        ["entity"] = e.Entity,
    }).ToArray());

    public static JsonArray HandlersToWriteJson(IEnumerable<EndpointInfo> stubs) =>
        new(stubs.Select(e => (JsonNode)new JsonObject
        {
            ["feature"] = e.Feature,
            ["operation"] = e.Operation,
            ["method"] = e.Method,
            ["route"] = e.Route,
        }).ToArray());

    public static void PrintHandlersToWrite(IReadOnlyList<EndpointInfo> stubs)
    {
        if (stubs.Count == 0)
        {
            return;
        }

        AnsiConsole.MarkupLineInterpolated($"[yellow]To write by hand:[/] {stubs.Count} bespoke handler(s) are stubs that throw NotImplementedException (answer 500) until you fill their 'handler-body' region: {string.Join(", ", stubs.Select(e => $"{e.Feature}.{e.Operation}"))}.");
    }

    public static void PrintEndpoints(IReadOnlyList<EndpointInfo> endpoints)
    {
        AnsiConsole.MarkupLineInterpolated($"[bold]Endpoints ({endpoints.Count}):[/]");
        foreach (var e in endpoints)
        {
            AnsiConsole.MarkupLineInterpolated($"  {e.Method,-6} {e.Route,-44} {e.Feature}.{e.Operation}");
        }
    }

    public static JsonObject Changes(SpecDiff? diff) => new()
    {
        ["added"] = CliOutput.Strings(diff?.Added ?? Array.Empty<string>()),
        ["changed"] = CliOutput.Strings(diff?.Changed ?? Array.Empty<string>()),
        ["renamed"] = CliOutput.Strings(diff?.Renamed ?? Array.Empty<string>()),
        ["removed"] = CliOutput.Strings(diff?.Removed ?? Array.Empty<string>()),
    };

    private static void Base(JsonObject json, SpecApplier.Assessment a)
    {
        json["spec"] = a.SpecPath;
        json["action"] = a.Action;
        json["solution"] = a.Spec?.Solution;
        json["root"] = a.Root;
        json["settings"] = a.Spec is null ? null : Settings(a.Spec);
    }

    // ---------- validate ----------

    public sealed record ValidateResult(
        string SpecPath,
        int ExitCode,
        SolutionSpec? Spec,
        IReadOnlyList<SpecDiagnostic> Errors,
        IReadOnlyList<SpecDiagnostic> Warnings,
        IReadOnlyList<EndpointInfo> Endpoints,
        int Entities,
        int Commands,
        int Queries)
    {
        /// <summary>The file was one feature (an <c>include:</c>d file), so it has no solution or settings of its own.</summary>
        public bool IsFeatureFile { get; init; }

        /// <summary>Bespoke handlers still to write (<see cref="SpecPlanner.HandlersToWrite"/>).</summary>
        public IReadOnlyList<EndpointInfo> HandlersToWrite { get; init; } = Array.Empty<EndpointInfo>();
    }

    public static JsonObject ValidateJson(ValidateResult r)
    {
        var json = CliOutput.Envelope("validate", r.ExitCode);
        json["spec"] = r.SpecPath;
        json["featureFile"] = r.IsFeatureFile;
        json["solution"] = r.IsFeatureFile ? null : r.Spec?.Solution;
        json["settings"] = r.Spec is null || r.IsFeatureFile ? null : Settings(r.Spec);
        json["summary"] = r.Spec is null ? null : new JsonObject
        {
            ["features"] = r.Spec.Features.Count,
            ["entities"] = r.Entities,
            ["bespokeCommands"] = r.Commands,
            ["bespokeQueries"] = r.Queries,
            ["endpoints"] = r.Endpoints.Count,
        };
        json["endpoints"] = Endpoints(r.Endpoints);
        json["handlersToWrite"] = HandlersToWriteJson(r.HandlersToWrite);
        json["errors"] = CliOutput.Diagnostics(r.Errors);
        json["warnings"] = CliOutput.Diagnostics(r.Warnings);
        return json;
    }

    public static void PrintValidate(ValidateResult r, bool verbose)
    {
        var file = Path.GetFileName(r.SpecPath);
        if (r.ExitCode != ExitCodes.Ok)
        {
            CliOutput.PrintErrors($"{file} is not valid ({r.Errors.Count} problem(s)):", r.Errors, file);
            CliOutput.PrintWarnings(r.Warnings, file);
            AnsiConsole.MarkupLine("Fix these and run validate again. 'architect-luna guide' explains every key; 'architect-luna schema' prints the JSON Schema.");
            return;
        }

        var spec = r.Spec!;
        if (r.IsFeatureFile)
        {
            AnsiConsole.MarkupLineInterpolated($"[green]{file} is a valid feature file:[/] {spec.Features[0].Name}, {r.Endpoints.Count} endpoint(s). Validate the spec that includes it to check the whole solution.");
            CliOutput.PrintWarnings(r.Warnings, file);
            if (verbose)
            {
                PrintEndpoints(r.Endpoints);
            }

            PrintHandlersToWrite(r.HandlersToWrite);
            return;
        }

        AnsiConsole.MarkupLineInterpolated($"[green]{file} is valid:[/] {spec.Solution}, {spec.Features.Count} feature(s), {r.Entities} entity(s), {r.Commands} bespoke command(s), {r.Queries} bespoke query(s), {r.Endpoints.Count} endpoint(s).");
        AnsiConsole.MarkupLineInterpolated($"  {SettingsLine(spec)}");
        CliOutput.PrintWarnings(r.Warnings, file);

        if (verbose)
        {
            PrintEndpoints(r.Endpoints);
        }

        PrintHandlersToWrite(r.HandlersToWrite);

        AnsiConsole.MarkupLineInterpolated($"Next: architect-luna plan {file}   (shows what apply would do, writes nothing)");
    }

    // ---------- plan ----------

    public static JsonObject PlanJson(SpecApplier.Assessment a, SpecPlanner.FilePlan? files, IReadOnlyList<EndpointInfo> endpoints)
    {
        var json = CliOutput.Envelope("plan", a.ExitCode);
        json["wouldApply"] = a.CanProceed;
        json["wroteFiles"] = false;
        Base(json, a);
        json["changes"] = Changes(a.Diff);
        json["endpoints"] = Endpoints(endpoints);
        json["handlersToWrite"] = HandlersToWriteJson(SpecPlanner.HandlersToWrite(a.Desired, a.Root));
        json["files"] = files is null ? null : new JsonObject
        {
            ["scaffold"] = files.Scaffold,
            ["create"] = CliOutput.Strings(files.Create),
            ["regenerate"] = files.Regenerate,
            ["delete"] = new JsonArray(files.Delete.Select(d => (JsonNode)new JsonObject { ["path"] = d.Path, ["handEdited"] = d.HandEdited }).ToArray()),
            ["keptRegions"] = CliOutput.Strings(files.KeptRegions),
            ["staleRegions"] = CliOutput.Strings(files.StaleRegions),
            ["overwrittenEdits"] = CliOutput.Strings(files.OverwrittenEdits),
            ["leftovers"] = CliOutput.Strings(files.Leftovers),
            ["moved"] = new JsonArray(files.Moved.Select(m => (JsonNode)new JsonObject { ["from"] = m.From, ["to"] = m.To }).ToArray()),
        };
        json["packs"] = PacksJson(a, files?.PackChanges ?? a.PackChanges);
        json["renderError"] = files?.RenderError;
        json["errors"] = CliOutput.Diagnostics(a.Errors);
        json["warnings"] = CliOutput.Diagnostics(a.Warnings);
        return json;
    }

    /// <summary>The plan's file counts for an existing solution; asks for --allow-removals only when apply would refuse.</summary>
    public static string FilesLine(SpecPlanner.FilePlan files, int exitCode) =>
        $"{files.Create.Count} new, {files.Regenerate} regenerated (hand-edited regions kept), {files.Delete.Count} to delete{(exitCode != ExitCodes.Ok ? " (needs --allow-removals)" : string.Empty)}.";

    public static void PrintPlan(SpecApplier.Assessment a, SpecPlanner.FilePlan? files, IReadOnlyList<EndpointInfo> endpoints, bool allowRemovals)
    {
        var file = a.SpecFileName;
        if (a.Spec is null)
        {
            CliOutput.PrintErrors(a.Heading, a.Errors, file);
            AnsiConsole.MarkupLineInterpolated($"[red]apply would stop here (exit code {a.ExitCode}). Nothing was written.[/]");
            return;
        }

        var verb = a.Action == "create" ? "create" : "update";
        AnsiConsole.MarkupLineInterpolated($"[bold]Plan for {file}:[/] {verb} {a.Spec.Solution} at {a.Root}");
        AnsiConsole.MarkupLineInterpolated($"  {SettingsLine(a.Spec)}");
        CliOutput.PrintWarnings(a.Warnings, file);

        if (files?.RenderError is { } renderError)
        {
            AnsiConsole.MarkupLine("[red]A template fails, so apply would write nothing:[/]");
            AnsiConsole.MarkupLineInterpolated($"  [red]- {renderError}[/]");
        }

        PrintPacks(a, files?.PackChanges ?? a.PackChanges);

        if (a.Diff is { } diff)
        {
            if (diff.IsEmpty)
            {
                AnsiConsole.MarkupLine("[bold]Changes:[/] none (the solution already matches the spec).");
            }
            else
            {
                AnsiConsole.MarkupLine("[bold]Changes:[/]");
                foreach (var (label, items) in new[] { ("added", diff.Added), ("changed", diff.Changed), ("renamed", diff.Renamed), ("removed", diff.Removed) })
                {
                    foreach (var item in items)
                    {
                        AnsiConsole.MarkupLineInterpolated($"  {label}: {item}");
                    }
                }
            }
        }

        if (endpoints.Count > 0)
        {
            PrintEndpoints(endpoints);
            PrintHandlersToWrite(SpecPlanner.HandlersToWrite(a.Desired, a.Root));
        }

        if (files is not null)
        {
            if (files.Scaffold)
            {
                AnsiConsole.MarkupLineInterpolated($"[bold]Files:[/] the solution scaffold (projects, Program.cs, tests, Docker, AGENTS.md) plus {files.Create.Count} generated file(s).");
            }
            else
            {
                AnsiConsole.MarkupLineInterpolated($"[bold]Files:[/] {FilesLine(files, a.ExitCode)}");
                PrintCapped("new", files.Create);
                foreach (var d in files.Delete.Where(d => d.HandEdited))
                {
                    AnsiConsole.MarkupLineInterpolated($"  delete: {d.Path} [yellow](hand-edited: a copy goes to .architect/removed/)[/]");
                }

                PrintCapped("delete", files.Delete.Where(d => !d.HandEdited).Select(d => d.Path).ToList());

                foreach (var path in files.OverwrittenEdits)
                {
                    AnsiConsole.MarkupLineInterpolated($"  [yellow]edits will be lost: {path} (changed outside a protected region; apply keeps a copy in {HandEdits.OverwrittenFolder}/)[/]");
                }

                foreach (var path in files.Leftovers)
                {
                    AnsiConsole.MarkupLineInterpolated($"  [yellow]kept: {path} (no longer generated, but may hold code of yours; delete it if you don't need it)[/]");
                }

                foreach (var (from, to) in files.Moved)
                {
                    AnsiConsole.MarkupLineInterpolated($"  [yellow]move hand-written code: {from} -> {to} (renamed entity; a copy goes to .architect/removed/)[/]");
                }

                foreach (var region in files.KeptRegions)
                {
                    AnsiConsole.MarkupLineInterpolated($"  keep hand edits: {region}");
                }

                foreach (var region in files.StaleRegions)
                {
                    AnsiConsole.MarkupLineInterpolated($"  [yellow]review: {region} (the generator's code for this edited region changed)[/]");
                }
            }
        }

        if (!a.CanProceed)
        {
            CliOutput.PrintErrors(a.Heading, a.Errors, file);
            AnsiConsole.MarkupLineInterpolated($"[red]apply would stop here (exit code {a.ExitCode}). Nothing was written.[/]");
            return;
        }

        AnsiConsole.MarkupLineInterpolated($"[green]Nothing was written.[/] Run 'architect-luna apply {file}{(allowRemovals ? " --allow-removals" : string.Empty)}' to do this.");
    }

    /// <summary>Long file lists stay readable: the first few, then a count (`--json` lists them all).</summary>
    private static void PrintCapped(string label, IReadOnlyList<string> paths, int cap = 8)
    {
        foreach (var path in paths.Take(cap))
        {
            AnsiConsole.MarkupLineInterpolated($"  {label}: {path}");
        }

        if (paths.Count > cap)
        {
            AnsiConsole.MarkupLineInterpolated($"  ... and {paths.Count - cap} more ('plan --json' lists every file).");
        }
    }

    // ---------- packs ----------

    /// <summary>The packs in use and how they differ from .architect/packs.lock, with the files each change touches.</summary>
    public static JsonObject PacksJson(SpecApplier.Assessment a, IReadOnlyList<ArchitectLuna.Core.Packs.PackChange> changes) => new()
    {
        ["inUse"] = new JsonArray(a.Packs.Entries.Select(e => (JsonNode)new JsonObject
        {
            ["id"] = e.Id,
            ["version"] = e.Version,
            ["source"] = e.Source,
            ["ref"] = e.Ref,
            ["packageVersion"] = e.PackageVersion,
            ["feed"] = e.Feed,
            ["path"] = e.Path,
            ["resolved"] = e.Resolved,
            ["contentHash"] = e.ContentHash,
            ["archiveSha256"] = e.ArchiveSha256,
        }).ToArray()),
        ["changes"] = new JsonArray(changes.Select(c => (JsonNode)new JsonObject
        {
            ["id"] = c.Id,
            ["kind"] = c.Kind,
            ["before"] = c.Before,
            ["after"] = c.After,
            ["files"] = CliOutput.Strings(c.Files),
        }).ToArray()),
    };

    /// <summary>One line per pack that differs from the lock, and the files it shapes (the first few).</summary>
    public static void PrintPacks(SpecApplier.Assessment a, IReadOnlyList<ArchitectLuna.Core.Packs.PackChange> changes)
    {
        if (!a.Packs.HasPacks && changes.Count == 0)
        {
            return;
        }

        var names = string.Join(", ", a.Packs.Entries.Skip(1).Select(e => $"{e.Id} {e.Version}"));
        AnsiConsole.MarkupLineInterpolated($"[bold]Packs:[/] {(names.Length == 0 ? "none" : names)}{(changes.Count == 0 ? " (match .architect/packs.lock)" : string.Empty)}");
        foreach (var change in changes)
        {
            AnsiConsole.MarkupLineInterpolated($"  {change.Describe()}");
            if (change.Kind == ArchitectLuna.Core.Packs.PackChange.Removed)
            {
                continue;
            }

            AnsiConsole.MarkupLineInterpolated($"    files it shapes ({change.Files.Count}){(change.Files.Count == 0 ? "." : ":")}");
            const int cap = 15;
            foreach (var path in change.Files.Take(cap))
            {
                AnsiConsole.MarkupLineInterpolated($"      {path}");
            }

            if (change.Files.Count > cap)
            {
                AnsiConsole.MarkupLineInterpolated($"      ... and {change.Files.Count - cap} more ('--json' lists every file).");
            }
        }
    }

    // ---------- apply ----------

    public static JsonObject ApplyJson(SpecApplier.ApplyResult r)
    {
        var a = r.Assessment;
        var json = CliOutput.Envelope("apply", r.ExitCode);
        Base(json, a);
        json["changes"] = Changes(a.Diff);
        json["handlersToWrite"] = HandlersToWriteJson(SpecPlanner.HandlersToWrite(a.Desired, a.Root));
        json["files"] = new JsonObject
        {
            ["generated"] = r.FileCount,
            ["removed"] = new JsonArray(r.Pruned.Select(p => (JsonNode)new JsonObject { ["path"] = p.RelativePath, ["backup"] = p.BackupPath }).ToArray()),
            ["staleRegions"] = CliOutput.Strings(r.StaleRegions),
            ["overwrittenEdits"] = new JsonArray(r.OverwrittenEdits.Select(f => (JsonNode)new JsonObject { ["path"] = f.RelativePath, ["backup"] = f.BackupPath }).ToArray()),
            ["leftovers"] = CliOutput.Strings(r.Leftovers),
            ["moved"] = new JsonArray(r.Moved.Select(m => (JsonNode)new JsonObject { ["from"] = m.From, ["to"] = m.To, ["backup"] = m.BackupPath }).ToArray()),
        };
        json["packs"] = PacksJson(a, r.PackChanges);
        json["migration"] = r.Migration is null ? null : new JsonObject
        {
            ["name"] = r.Migration.Name,
            ["losesData"] = r.Migration.LosesData,
            ["message"] = r.Migration.Message,
        };
        json["errors"] = CliOutput.Diagnostics(r.Errors);
        json["warnings"] = CliOutput.Diagnostics(r.Warnings);
        json["next"] = r.ExitCode == ExitCodes.Ok && a.Root is not null
            ? CliOutput.Strings(new[] { $"dotnet build \"{a.Root}\"", $"dotnet test \"{a.Root}\"" })
            : new JsonArray();
        return json;
    }

    public static void PrintApply(SpecApplier.ApplyResult r)
    {
        var a = r.Assessment;
        var file = a.SpecFileName;
        CliOutput.PrintWarnings(a.Warnings, file);
        if (r.ExitCode != ExitCodes.Ok)
        {
            CliOutput.PrintErrors(r.Heading, r.Errors, file);
            return;
        }

        var spec = a.Spec!;
        var model = a.Desired!;
        if (a.Action == "create")
        {
            var entities = model.Features.Sum(f => f.Entities.Count);
            AnsiConsole.MarkupLineInterpolated($"[green]Created {spec.Solution} at {a.Root} from {file}: {model.Features.Count} feature(s) and {entities} entity(s) (adapter: {spec.Adapter}, persistence: {spec.Persistence}, architecture: {spec.Architecture}, api-style: {spec.ApiStyle}, framework: {spec.Framework}, solution format: {spec.SolutionFormat}).[/]");
        }
        else if (a.Diff!.IsEmpty)
        {
            AnsiConsole.MarkupLineInterpolated($"[green]{spec.Solution} already matches {file}; regenerated with no model changes.[/]");
        }
        else
        {
            AnsiConsole.MarkupLineInterpolated($"[green]Updated {spec.Solution} from {file}:[/]");
            foreach (var (label, items) in new[] { ("added", a.Diff.Added), ("changed", a.Diff.Changed), ("renamed", a.Diff.Renamed), ("removed", a.Diff.Removed) })
            {
                foreach (var item in items)
                {
                    AnsiConsole.MarkupLineInterpolated($"  [green]{label}:[/] {item}");
                }
            }
        }

        PrintPacks(a, r.PackChanges);
        PrintHandlersToWrite(SpecPlanner.HandlersToWrite(model, a.Root));
        AnsiConsole.MarkupLineInterpolated($"Next: dotnet build \"{a.Root}\" && dotnet test \"{a.Root}\"");
    }
}
