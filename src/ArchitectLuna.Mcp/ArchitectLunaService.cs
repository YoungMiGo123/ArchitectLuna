using System.Diagnostics;
using System.Text.Json.Nodes;
using ArchitectLuna.Cli.Commands;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Spec;
using ModelContextProtocol;
using Spectre.Console;

namespace ArchitectLuna.Mcp;

/// <summary>
/// Everything the MCP tools do, as plain methods returning the same JSON documents the CLI prints
/// with <c>--json</c> (<c>command</c>, <c>ok</c>, <c>exitCode</c>, <c>errors[]</c> with
/// <c>code</c>/<c>path</c>/<c>line</c>/<c>column</c>/<c>suggestion</c>, ...). It calls the CLI's
/// own services in-process (<see cref="SpecApplier"/>, <see cref="SpecPlanner"/>,
/// <see cref="SpecReports"/>), so the CLI and the server can't disagree.
/// <para>
/// The generator keeps static state (the Spectre console it reports progress on), so calls run one
/// at a time; whatever a call prints is captured and returned as <c>log</c> (and echoed to stderr).
/// Every path goes through <see cref="WorkspaceRoots"/> first.
/// </para>
/// </summary>
public sealed class ArchitectLunaService(WorkspaceRoots roots)
{
    public const string OutsideWorkspaceCode = "outside-workspace";
    public const string SampleNotFoundCode = "sample-not-found";
    public const string NotASolutionCode = "not-a-solution";
    public const string BuildFailedCode = "build-failed";

    private const string SamplePrefix = "ArchitectLuna.Mcp.Samples/";
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly TimeSpan BuildTimeout = TimeSpan.FromMinutes(15);

    public WorkspaceRoots Roots => roots;

    // ---------- reference ----------

    public static string Guide() => GuideCommand.Text();

    public static string Schema() => SpecSchema.Build(SpecApplier.Vocabulary);

    /// <summary>Every sample as one self-contained spec: name (<c>billing.yaml</c>) to YAML text.</summary>
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Samples = new(LoadSamples);

    public static IReadOnlyList<string> SampleNames() => Samples.Value.Keys.Order(StringComparer.Ordinal).ToList();

    /// <summary>The sample's text, or null if there is no sample by that name (".yaml" optional).</summary>
    public static string? Sample(string name) =>
        Samples.Value.GetValueOrDefault(name.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) ? name : name + ".yaml");

    /// <summary>
    /// The repo's samples are folders (solution.yaml including one file per feature). get_sample
    /// returns those files; the resource, which is a single text, has the features inlined.
    /// </summary>
    private static IReadOnlyDictionary<string, string> LoadSamples()
    {
        var assembly = typeof(ArchitectLunaService).Assembly;
        var scratch = Directory.CreateTempSubdirectory("architect-luna-samples-");
        try
        {
            foreach (var resource in assembly.GetManifestResourceNames().Where(n => n.StartsWith(SamplePrefix, StringComparison.Ordinal)))
            {
                var file = Path.Combine(scratch.FullName, resource[SamplePrefix.Length..].Replace('\\', '/'));
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var source = assembly.GetManifestResourceStream(resource)!;
                using var target = File.Create(file);
                source.CopyTo(target);
            }

            return scratch.GetDirectories().ToDictionary(
                folder => folder.Name + ".yaml",
                folder => SpecWriter.Write(
                    SpecLoader.LoadFile(Path.Combine(folder.FullName, "solution.yaml"), SpecApplier.Vocabulary).Spec
                        ?? throw new InvalidOperationException($"The bundled sample '{folder.Name}' is not a valid spec."),
                    $"ArchitectLuna sample '{folder.Name}'. Shown as one text; get_sample returns its real files, one per feature. Write yours that way too."),
                StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            scratch.Delete(recursive: true);
        }
    }

    public JsonObject ListSamples()
    {
        var json = CliOutput.Envelope("list_samples", ExitCodes.Ok);
        json["samples"] = new JsonArray(SampleNames().Select(name =>
        {
            var text = Sample(name)!;
            var loaded = SpecLoader.Load(text, SpecApplier.Vocabulary);
            return (JsonNode)new JsonObject
            {
                ["name"] = name,
                ["uri"] = $"architect-luna://samples/{name}",
                ["solution"] = loaded.Spec?.Solution,
                ["settings"] = loaded.Spec is null ? null : SpecReports.Settings(loaded.Spec),
                ["features"] = loaded.Spec is null ? null : CliOutput.Strings(loaded.Spec.Features.Select(f => f.Name)),
            };
        }).ToArray());
        return json;
    }

    public JsonObject GetSample(string name)
    {
        var text = Sample(name);
        if (text is null)
        {
            return Failure("get_sample", ExitCodes.InvalidSpec, SampleNotFoundCode, $"There is no sample called '{name}'. Samples: {string.Join(", ", SampleNames())}.");
        }

        var json = CliOutput.Envelope("get_sample", ExitCodes.Ok);
        json["name"] = name.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) ? name : name + ".yaml";
        json["files"] = new JsonArray(SampleFiles(name).Select(f => (JsonNode)new JsonObject { ["path"] = f.Path, ["text"] = f.Text }).ToArray());
        json["next"] = CliOutput.Strings(new[] { "Lay your own spec out the same way: one file per feature. Save the feature files first and solution.yaml last, so its include finds them." });
        return json;
    }

    /// <summary>A sample's spec files as they are in the repo, solution.yaml first.</summary>
    private static IEnumerable<(string Path, string Text)> SampleFiles(string name)
    {
        var assembly = typeof(ArchitectLunaService).Assembly;
        var folder = (name.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) ? name[..^5] : name) + "/";
        return assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(SamplePrefix, StringComparison.Ordinal))
            .Select(n => (Resource: n, Path: n[SamplePrefix.Length..].Replace('\\', '/')))
            .Where(f => f.Path.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
            .Select(f => (f.Resource, Path: f.Path[folder.Length..]))
            .OrderBy(f => f.Path != "solution.yaml").ThenBy(f => f.Path, StringComparer.Ordinal)
            .Select(f =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(f.Resource)!);
                return (f.Path, reader.ReadToEnd());
            });
    }

    // ---------- specs ----------

    public Task<JsonObject> InitSpecAsync(string? path, string? solution, string? adapter, string? persistence, string? architecture, string? apiStyle, bool overwrite, bool writeSchema, CancellationToken cancellationToken, string? framework = null) =>
        RunAsync("init_spec", () =>
        {
            var target = roots.Resolve(path ?? "architect.yaml", "Spec path");
            if (File.Exists(target) && !overwrite)
            {
                return Failure("init_spec", ExitCodes.Refused, CliErrorCodes.FileExists, $"'{target}' already exists. Pass overwrite: true to replace it, or edit it with write_spec.");
            }

            var name = solution ?? SpecInitCommand.SolutionNameFrom(Path.GetDirectoryName(target)!);
            var text = SpecInitCommand.Starter(name, adapter, persistence, architecture, apiStyle, writeSchemaHint: writeSchema, framework: framework);
            var loaded = SpecInitCommand.CheckStarter(text);
            if (!loaded.Success)
            {
                var invalid = CliOutput.Envelope("init_spec", ExitCodes.Usage);
                invalid["errors"] = CliOutput.Diagnostics(loaded.Diagnostics);
                return invalid;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, text);
            // The example is returned, not written: this server can't delete files, so a leftover would end up in the solution.
            Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(target)!, SpecInitCommand.FeaturesFolder));
            if (writeSchema)
            {
                SpecExportCommand.WriteSchemaNextTo(target);
            }

            var json = CliOutput.Envelope("init_spec", ExitCodes.Ok);
            json["spec"] = target;
            json["solution"] = name;
            json["text"] = text;
            json["errors"] = new JsonArray();
            json["exampleFeature"] = new JsonObject
            {
                ["path"] = $"{SpecInitCommand.FeaturesFolder}/{SpecInitCommand.ExampleFeatureFile}",
                ["text"] = SpecInitCommand.ExampleFeature,
            };
            json["next"] = CliOutput.Strings(new[] { "Write one file per feature (write_spec) in features/, or features/<module>/ when it has a module; exampleFeature shows the format and was not saved. Then validate_spec on the spec above, plan, apply." });
            return json;
        }, cancellationToken);

    public Task<JsonObject> WriteSpecAsync(string path, string text, CancellationToken cancellationToken) =>
        RunAsync("write_spec", () =>
        {
            var target = roots.Resolve(path, "Spec path");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllText(target, text);

            // The editor hint points at a schema file beside the spec; make sure it is there.
            if (text.Contains(SpecSchema.FileName, StringComparison.Ordinal) && !File.Exists(Path.Combine(Path.GetDirectoryName(target)!, SpecSchema.FileName)))
            {
                SpecExportCommand.WriteSchemaNextTo(target);
            }

            var json = SpecReports.ValidateJson(ValidateCommand.Validate(target));
            json["command"] = "write_spec";
            json["wrote"] = target;
            if (json["summary"]?["features"]?.GetValue<int>() > 1 && SpecLoader.Load(text, SpecApplier.Vocabulary).Success)
            {
                // It loads without its folder, so every feature is inline.
                json["next"] = CliOutput.Strings(new[] { "This puts several features in one file. Unless the person asked for that, write one file per feature in features/ and list 'include: [features]' here instead." });
            }

            return json;
        }, cancellationToken);

    public Task<JsonObject> ValidateSpecAsync(string? specPath, string? specText, CancellationToken cancellationToken) =>
        RunAsync("validate_spec", () =>
        {
            if (specText is not null)
            {
                var scratch = Directory.CreateTempSubdirectory("architect-luna-mcp-");
                try
                {
                    var file = Path.Combine(scratch.FullName, "spec.yaml");
                    File.WriteAllText(file, specText);
                    var inline = SpecReports.ValidateJson(ValidateCommand.Validate(file));
                    inline["command"] = "validate_spec";
                    inline["spec"] = "(specText)";
                    return inline;
                }
                finally
                {
                    scratch.Delete(recursive: true);
                }
            }

            if (specPath is null)
            {
                return Failure("validate_spec", ExitCodes.Usage, CliErrorCodes.Usage, "Pass specPath (a spec file) or specText (the spec's YAML).");
            }

            var json = SpecReports.ValidateJson(ValidateCommand.Validate(roots.Resolve(specPath, "Spec path")));
            json["command"] = "validate_spec";
            return json;
        }, cancellationToken);

    public Task<JsonObject> ExportSpecAsync(string solutionDirectory, string? path, bool overwrite, CancellationToken cancellationToken) =>
        RunAsync("export_spec", () =>
        {
            var root = roots.Resolve(solutionDirectory, "Solution folder");
            if (!File.Exists(Path.Combine(root, ".architect", "model.yaml")))
            {
                return Failure("export_spec", ExitCodes.InvalidSpec, NotASolutionCode, $"'{root}' is not an ArchitectLuna solution (no .architect/model.yaml).");
            }

            var target = roots.Resolve(path ?? Path.Combine(root, "architect.yaml"), "Spec path");
            if (File.Exists(target) && !overwrite)
            {
                return Failure("export_spec", ExitCodes.Refused, CliErrorCodes.FileExists, $"'{target}' already exists. Pass overwrite: true to replace it.");
            }

            var text = SpecExportCommand.Export(root, target, writeSchema: true);
            var json = CliOutput.Envelope("export_spec", ExitCodes.Ok);
            json["spec"] = target;
            json["root"] = root;
            json["text"] = text;
            json["errors"] = new JsonArray();
            return json;
        }, cancellationToken);

    // ---------- packs ----------

    public Task<JsonObject> ListPacksAsync(string solutionDirectory, CancellationToken cancellationToken) =>
        RunAsync("list_packs", () =>
        {
            var root = roots.Resolve(solutionDirectory, "Solution folder");
            if (!File.Exists(Path.Combine(root, ".architect", "model.yaml")))
            {
                return Failure("list_packs", ExitCodes.InvalidSpec, NotASolutionCode, $"'{root}' is not an ArchitectLuna solution (no .architect/model.yaml).");
            }

            return ArchitectLuna.Cli.Packs.PackOperations.ListJson(ArchitectLuna.Cli.Packs.PackOperations.List(root));
        }, cancellationToken);

    public Task<JsonObject> UpdatePacksAsync(string solutionDirectory, string? id, CancellationToken cancellationToken) =>
        RunAsync("update_packs", () =>
        {
            var root = roots.Resolve(solutionDirectory, "Solution folder");
            if (!File.Exists(Path.Combine(root, ".architect", "model.yaml")))
            {
                return Failure("update_packs", ExitCodes.InvalidSpec, NotASolutionCode, $"'{root}' is not an ArchitectLuna solution (no .architect/model.yaml).");
            }

            var result = ArchitectLuna.Cli.Packs.PackOperations.Update(root, id is null ? Array.Empty<string>() : new[] { id });
            var json = CliOutput.Envelope("update_packs", result.ExitCode);
            json["changes"] = new JsonArray(result.Changes.Select(c => (JsonNode)new JsonObject { ["id"] = c.Id, ["kind"] = c.Kind, ["before"] = c.Before, ["after"] = c.After }).ToArray());
            json["errors"] = CliOutput.Strings(result.Errors);
            return json;
        }, cancellationToken);

    // ---------- plan / apply ----------

    public Task<JsonObject> PlanAsync(string specPath, string? outputDirectory, bool allowRemovals, CancellationToken cancellationToken) =>
        RunAsync("plan", () =>
        {
            var (assessment, refusal) = AssessInsideWorkspace("plan", specPath, outputDirectory, allowRemovals);
            if (refusal is not null)
            {
                return refusal;
            }

            return SpecReports.PlanJson(assessment!, SpecPlanner.Files(assessment!), SpecPlanner.Endpoints(assessment!));
        }, cancellationToken);

    public Task<JsonObject> ApplyAsync(string specPath, string? outputDirectory, bool allowRemovals, bool format, CancellationToken cancellationToken, IProgress<ProgressNotificationValue>? progress = null) =>
        RunAsync("apply", () =>
        {
            var (assessment, refusal) = AssessInsideWorkspace("apply", specPath, outputDirectory, allowRemovals);
            if (refusal is not null)
            {
                return refusal;
            }

            var result = SpecApplier.Apply(new SpecApplier.Options(assessment!.SpecPath, outputDirectory is null ? null : roots.Resolve(outputDirectory, "Output folder"), allowRemovals, format));
            return SpecReports.ApplyJson(result);
        }, cancellationToken, progress);

    /// <summary>
    /// Assesses the spec and checks the solution folder apply would write lands inside the
    /// workspace, before anything else happens.
    /// </summary>
    private (SpecApplier.Assessment? Assessment, JsonObject? Refusal) AssessInsideWorkspace(string command, string specPath, string? outputDirectory, bool allowRemovals)
    {
        var spec = roots.Resolve(specPath, "Spec path");
        var output = outputDirectory is null ? null : roots.Resolve(outputDirectory, "Output folder");
        var assessment = SpecApplier.Assess(spec, output, allowRemovals);
        if (assessment.Root is { } root && !roots.IsInside(root))
        {
            return (null, Failure(command, ExitCodes.Refused, OutsideWorkspaceCode, $"The solution would go to '{root}', which is outside the folders this server may use ({string.Join(", ", roots.Roots)}). Pass an outputDirectory inside one of them."));
        }

        return (assessment, null);
    }

    // ---------- build ----------

    public Task<JsonObject> BuildSolutionAsync(string solutionDirectory, bool runTests, CancellationToken cancellationToken, IProgress<ProgressNotificationValue>? progress = null) =>
        RunAsync("build_solution", () =>
        {
            var root = roots.Resolve(solutionDirectory, "Solution folder");
            if (!Directory.Exists(root))
            {
                return Failure("build_solution", ExitCodes.InvalidSpec, NotASolutionCode, $"'{root}' does not exist.");
            }

            var steps = new JsonArray();
            var exitCode = ExitCodes.Ok;
            foreach (var verb in runTests ? new[] { "build", "test" } : new[] { "build" })
            {
                var (code, output) = RunDotnet(root, verb, cancellationToken);
                var lines = output.Split('\n', StringSplitOptions.TrimEntries);
                steps.Add(new JsonObject
                {
                    ["step"] = $"dotnet {verb}",
                    ["ok"] = code == 0,
                    ["exitCode"] = code,
                    ["errors"] = CliOutput.Strings(lines.Where(l => l.Contains(": error ", StringComparison.Ordinal) || l.StartsWith("Failed ", StringComparison.Ordinal)).Distinct().Take(50)),
                    ["outputTail"] = string.Join('\n', lines.TakeLast(40)),
                });
                if (code != 0)
                {
                    exitCode = ExitCodes.Failed;
                    break;
                }
            }

            var json = CliOutput.Envelope("build_solution", exitCode);
            json["root"] = root;
            json["steps"] = steps;
            json["errors"] = exitCode == ExitCodes.Ok
                ? new JsonArray()
                : CliOutput.Diagnostics(new[] { new SpecDiagnostic(BuildFailedCode, "The solution did not build or its tests failed; see steps[].errors and outputTail.") });
            return json;
        }, cancellationToken, progress);

    private static (int ExitCode, string Output) RunDotnet(string root, string verb, CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add(verb);
        psi.ArgumentList.Add("-nologo");
        psi.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        psi.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start 'dotnet'.");
        process.StandardInput.Close();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var cancel = cancellationToken.Register(() => TryKill(process));
        if (!process.WaitForExit(BuildTimeout))
        {
            TryKill(process);
            return (ExitCodes.Failed, $"'dotnet {verb}' did not finish within {BuildTimeout.TotalMinutes:0} minutes and was stopped.");
        }

        process.WaitForExit();
        return (process.ExitCode, stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult());
    }

    private static void TryKill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch
        {
            // best effort
        }
    }

    // ---------- plumbing ----------

    private static JsonObject Failure(string command, int exitCode, string code, string message)
    {
        var json = CliOutput.Envelope(command, exitCode);
        json["errors"] = CliOutput.Diagnostics(new[] { new SpecDiagnostic(code, message) });
        return json;
    }

    /// <summary>
    /// Runs one call at a time, with the generator's console output captured into <c>log</c>, and
    /// turns a refused path or an unexpected exception into a normal error result. Long calls
    /// (apply, build) send a progress notification every few seconds when the client asked for
    /// progress, which keeps clients that reset their timeout on progress from giving up.
    /// </summary>
    private static async Task<JsonObject> RunAsync(string command, Func<JsonObject> work, CancellationToken cancellationToken, IProgress<ProgressNotificationValue>? progress = null)
    {
        var started = Stopwatch.StartNew();
        using var heartbeat = progress is null
            ? null
            : new Timer(
                _ => progress.Report(new ProgressNotificationValue { Progress = (float)Math.Round(started.Elapsed.TotalSeconds), Message = $"{command} is still running ({started.Elapsed.TotalSeconds:0}s)" }),
                null,
                TimeSpan.FromSeconds(5),
                TimeSpan.FromSeconds(5));

        await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        var previous = AnsiConsole.Console;
        var capture = new StringWriter();
        AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Out = new AnsiConsoleOutput(capture),
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Interactive = InteractionSupport.No,
        });
        AnsiConsole.Profile.Width = 200;
        try
        {
            JsonObject result;
            try
            {
                result = await Task.Run(work, cancellationToken).ConfigureAwait(false);
            }
            catch (OutsideWorkspaceException ex)
            {
                result = Failure(command, ExitCodes.Refused, OutsideWorkspaceCode, ex.Message);
            }
            catch (ArgumentException ex)
            {
                result = Failure(command, ExitCodes.Usage, CliErrorCodes.Usage, ex.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                result = Failure(command, ExitCodes.Failed, CliErrorCodes.Unexpected, $"{ex.GetType().Name}: {ex.Message}");
            }

            var log = capture.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (log.Length > 0)
            {
                result["log"] = CliOutput.Strings(log);
                Console.Error.WriteLine(string.Join(Environment.NewLine, log));
            }

            return result;
        }
        finally
        {
            AnsiConsole.Console = previous;
            Gate.Release();
        }
    }
}
