using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using ArchitectLuna.Cli.Output;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace ArchitectLuna.Mcp;

/// <summary>
/// The MCP tools. Each is a thin wrapper over <see cref="ArchitectLunaService"/>: it returns the
/// result both as JSON text (for any client) and as structured content, with <c>isError</c> set when
/// <c>exitCode</c> isn't 0. The tools talk in spec files and plans, not in .NET specifics, so the
/// same surface fits when the engine grows other target languages.
/// </summary>
[McpServerToolType]
public sealed class ArchitectLunaTools(ArchitectLunaService service)
{
    [McpServerTool(Name = "get_guide", Title = "Read the ArchitectLuna guide", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("The full usage guide (Markdown): the spec file format with every key and its allowed values, the workflow (validate, plan, apply), the guardrails and the exit codes. Read it once before writing a spec.")]
    public static string GetGuide() => ArchitectLunaService.Guide();

    [McpServerTool(Name = "get_schema", Title = "Get the spec JSON Schema", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("The JSON Schema for ArchitectLuna spec files (the YAML that describes a whole solution). Generated from the same definition the loader uses.")]
    public static string GetSchema() => ArchitectLunaService.Schema();

    [McpServerTool(Name = "list_samples", Title = "List sample specs", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the sample spec files that ship with ArchitectLuna, with their settings and features. Read one with get_sample to copy its patterns and its layout (one file per feature).")]
    public CallToolResult ListSamples() => ToResult(service.ListSamples());

    [McpServerTool(Name = "get_sample", Title = "Read a sample spec", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Returns the files of one sample spec (see list_samples): solution.yaml with the settings, and one file per feature. Lay your own spec out the same way.")]
    public CallToolResult GetSample(
        [Description("Sample name, e.g. 'billing.yaml' or 'billing'.")] string name) =>
        ToResult(service.GetSample(name));

    [McpServerTool(Name = "init_spec", Title = "Create a starter spec", Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Writes a commented starter spec (every option with its allowed values, features included from a features/ folder) and the JSON Schema beside it. Returns the spec text and an example feature file, which is not saved. Next: write one file per feature with write_spec, then validate_spec, plan and apply.")]
    public async Task<CallToolResult> InitSpec(
        [Description("Where to write the spec, relative to the workspace root or absolute inside it. Default: architect.yaml.")] string path = "",
        [Description("Solution name, a C# name such as BillingService. Default: from the folder name.")] string solution = "",
        [Description("mediator (default) or wolverine.")] string adapter = "",
        [Description("in-memory (default), none, efcore-postgres, efcore-sqlserver or marten.")] string persistence = "",
        [Description("clean-architecture (default) or vertical-slice.")] string architecture = "",
        [Description("minimal-api (default) or controllers.")] string apiStyle = "",
        [Description("Replace the file if it already exists.")] bool overwrite = false,
        [Description("net10.0 (default) or net11.0.")] string framework = "",
        CancellationToken cancellationToken = default) =>
        ToResult(await service.InitSpecAsync(N(path), N(solution), N(adapter), N(persistence), N(architecture), N(apiStyle), overwrite, writeSchema: true, cancellationToken, N(framework)));

    [McpServerTool(Name = "write_spec", Title = "Save a spec file", Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Saves spec YAML to a file inside the workspace (creating or replacing it) and validates it. Use one file per feature: write features/<feature>.yaml (or features/<module>/<feature>.yaml) for each, then the solution spec with 'include: [features]'. A feature file is checked on its own; validate the solution spec to check them together. For clients that can't write files themselves. The result is validate_spec's: fix any errors (each has a line, column, path and often a suggestion) and write again.")]
    public async Task<CallToolResult> WriteSpec(
        [Description("Spec file path, relative to the workspace root or absolute inside it, e.g. solution.yaml or features/billing/invoices.yaml.")] string path,
        [Description("The file's complete YAML: a solution spec, or one feature (module, name, entities, commands, queries).")] string text,
        CancellationToken cancellationToken = default) =>
        ToResult(await service.WriteSpecAsync(path, text, cancellationToken));

    [McpServerTool(Name = "validate_spec", Title = "Validate a spec", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Checks a spec without writing anything: the file format (every problem with line, column, path, code and a did-you-mean where one exists) and the model it describes (duplicates, route clashes). warnings[] lists types and rules it doesn't know: fix the typos, leave the person's own. Also lists the endpoints and the bespoke handlers you will need to write. Pass specPath or specText. Loop until ok is true. Also takes one feature file on its own.")]
    public async Task<CallToolResult> ValidateSpec(
        [Description("Path to a spec file in the workspace.")] string specPath = "",
        [Description("Spec YAML to check directly, instead of a file.")] string specText = "",
        CancellationToken cancellationToken = default) =>
        ToResult(await service.ValidateSpecAsync(N(specPath), N(specText), cancellationToken));

    [McpServerTool(Name = "plan", Title = "Preview what apply would do", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Dry run of apply: create or update, the model changes (added/changed/removed), the endpoints, every file it would create or delete, hand-edited regions it keeps, files whose edits outside a region it would overwrite (files.overwrittenEdits), and whether it would stop (exitCode 1 invalid spec, 2 refused for safety). Writes nothing.")]
    public async Task<CallToolResult> Plan(
        [Description("Path to the spec file in the workspace.")] string specPath,
        [Description("Folder to create the solution in (it goes in <outputDirectory>/<solution>). Default: the spec's folder. Not needed when the spec sits inside an existing solution.")] string outputDirectory = "",
        [Description("Preview removals of features, entities, fields, commands or queries.")] bool allowRemovals = false,
        CancellationToken cancellationToken = default) =>
        ToResult(await service.PlanAsync(specPath, N(outputDirectory), allowRemovals, cancellationToken));

    [McpServerTool(Name = "apply", Title = "Generate or update the solution", Destructive = true, Idempotent = true, OpenWorld = false)]
    [Description("Builds the whole solution a spec describes (first run), or brings it up to date when the spec changes. Takes about a minute for a new solution (it restores NuGet packages). Hand-written code inside protected regions is kept; a file edited outside one is copied to .architect/overwritten/ before it is overwritten (files.overwrittenEdits). Removals are refused unless allowRemovals is true; only pass it when the person asked to remove those things (hand-edited files are backed up to .architect/removed/). Afterwards run build_solution (or dotnet build and dotnet test).")]
    public async Task<CallToolResult> Apply(
        [Description("Path to the spec file in the workspace.")] string specPath,
        [Description("Folder to create the solution in (it goes in <outputDirectory>/<solution>). Default: the spec's folder. Not needed when the spec sits inside an existing solution.")] string outputDirectory = "",
        [Description("Let the spec remove features, entities, fields, commands or queries. Only when the person asked for the removal.")] bool allowRemovals = false,
        [Description("Clean up the code with 'dotnet format' afterwards. Default: true; pass false only to save time while iterating.")] bool format = true,
        IProgress<ProgressNotificationValue>? progress = null,
        CancellationToken cancellationToken = default) =>
        ToResult(await service.ApplyAsync(specPath, N(outputDirectory), allowRemovals, format, cancellationToken, progress));

    [McpServerTool(Name = "export_spec", Title = "Export a spec from a solution", Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Writes a spec file describing an existing ArchitectLuna solution (for example one built with the add commands), so it can be maintained with apply from then on. Returns the spec text.")]
    public async Task<CallToolResult> ExportSpec(
        [Description("The solution's root folder (the one holding .architect/model.yaml).")] string solutionDirectory,
        [Description("Where to write the spec. Default: architect.yaml in the solution folder.")] string path = "",
        [Description("Replace the file if it already exists.")] bool overwrite = false,
        CancellationToken cancellationToken = default) =>
        ToResult(await service.ExportSpecAsync(solutionDirectory, N(path), overwrite, cancellationToken));

    [McpServerTool(Name = "list_packs", Title = "List a solution's packs", ReadOnly = true, Idempotent = true, OpenWorld = true)]
    [Description("The packs a solution uses (the built-in dotnet-api first): version, source, content hash, what each one overrides, fills and adds, and whether it matches .architect/packs.lock. Packs are listed in the spec's 'packs:' (a folder, or an https, git, NuGet, S3 or Azure Blob source, each pinned in the lock); apply reports which pack changed and which files it shapes.")]
    public async Task<CallToolResult> ListPacks(
        [Description("The solution's root folder (the one holding .architect/model.yaml).")] string solutionDirectory,
        CancellationToken cancellationToken = default) =>
        ToResult(await service.ListPacksAsync(solutionDirectory, cancellationToken));

    [McpServerTool(Name = "update_packs", Title = "Accept pack changes in the lock", Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description("Re-reads the solution's packs (downloads URL packs again) and rewrites .architect/packs.lock, accepting their changes on purpose, as 'apply --locked' (CI) requires. Doesn't regenerate: run apply afterwards. Only when the person asked to accept the change.")]
    public async Task<CallToolResult> UpdatePacks(
        [Description("The solution's root folder (the one holding .architect/model.yaml).")] string solutionDirectory,
        [Description("Only this pack id (default: all).")] string id = "",
        CancellationToken cancellationToken = default) =>
        ToResult(await service.UpdatePacksAsync(solutionDirectory, N(id), cancellationToken));

    [McpServerTool(Name = "build_solution", Title = "Build (and test) a generated solution", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Runs 'dotnet build' (and 'dotnet test' with runTests) in a generated solution's folder and returns the errors and the end of the output. Use it after apply when you can't run commands yourself.")]
    public async Task<CallToolResult> BuildSolution(
        [Description("The solution's root folder (apply's result gives it as root).")] string solutionDirectory,
        [Description("Also run the solution's tests.")] bool runTests = false,
        IProgress<ProgressNotificationValue>? progress = null,
        CancellationToken cancellationToken = default) =>
        ToResult(await service.BuildSolutionAsync(solutionDirectory, runTests, cancellationToken, progress));

    /// <summary>
    /// Optional text arguments are plain strings defaulting to "" (not nullable), so their schema is
    /// a single <c>"type": "string"</c> every client and model provider accepts; "" means not given.
    /// </summary>
    private static string? N(string value) => string.IsNullOrEmpty(value) ? null : value;

    /// <summary>JSON text for every client, the same document as structured content, isError when exitCode isn't 0.</summary>
    public static CallToolResult ToResult(JsonObject json) => new()
    {
        Content = [new TextContentBlock { Text = CliOutput.ToJson(json) }],
        StructuredContent = JsonSerializer.SerializeToElement(json),
        IsError = json["exitCode"]?.GetValue<int>() is { } code && code != ExitCodes.Ok,
    };
}
