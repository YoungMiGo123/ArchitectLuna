using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ArchitectLuna.Core.Spec;
using Spectre.Console;

namespace ArchitectLuna.Cli.Output;

/// <summary>
/// Exit codes every command uses (docs/plans/008-ai-native-cli.md, decision 5). Agents and scripts
/// branch on these; they are part of the CLI's contract and printed in `--help` and the guide.
/// </summary>
public static class ExitCodes
{
    /// <summary>Success (for `plan`: `apply` would go ahead).</summary>
    public const int Ok = 0;

    /// <summary>The spec (or the model it describes) is invalid: fix the spec.</summary>
    public const int InvalidSpec = 1;

    /// <summary>Refused for safety: removals without --allow-removals, fixed settings changed, target folder taken.</summary>
    public const int Refused = 2;

    /// <summary>Failed while running: a missing .NET SDK, a failing `dotnet` call, generation errors.</summary>
    public const int Failed = 3;

    /// <summary>Bad command line: unknown command or option, missing argument.</summary>
    public const int Usage = 64;

    public const string HelpText = "Exit codes: 0 ok, 1 invalid spec, 2 refused for safety, 3 failed while running, 64 bad command line.";
}

/// <summary>Stable error codes for problems found outside the spec file itself (spec codes: <see cref="SpecErrorCodes"/>).</summary>
public static class CliErrorCodes
{
    public const string SpecNotFound = "spec-not-found";
    public const string TargetExists = "target-exists";
    public const string FixedSettingChanged = "fixed-setting-changed";
    public const string RemovalNeedsFlag = "removal-needs-flag";
    public const string RetiredAdapter = "retired-adapter";
    public const string SdkMissing = "sdk-missing";
    public const string DotnetFailed = "dotnet-failed";
    public const string GenerationFailed = "generation-failed";

    /// <summary>A warning: an EF Core solution without a Migrations project changes its entities.</summary>
    public const string DatabaseNeedsUpdate = "database-needs-update";
    public const string MigrationNotAdded = "migration-not-added";
    public const string MigrationPending = "migration-pending";
    public const string ExistingRowsFilled = "existing-rows-filled";
    public const string ColumnShortened = "column-shortened";
    public const string FileExists = "file-exists";
    public const string Usage = "usage";

    /// <summary>A pack couldn't be loaded or layered (bad pack.yaml, unknown id, download or checksum problem).</summary>
    public const string PackInvalid = "pack-invalid";

    /// <summary>--locked: a pack differs from .architect/packs.lock.</summary>
    public const string PacksNotLocked = "packs-not-locked";

    /// <summary>A template failed to render, or two templates write one path; nothing was written.</summary>
    public const string TemplateFailed = "template-failed";
    public const string Unexpected = "unexpected";
}

/// <summary>
/// Human output by default, one JSON document with `--json`. In JSON mode everything Spectre would
/// print (progress, warnings) goes to stderr, so stdout holds nothing but the result and can be
/// parsed as is.
/// </summary>
public static class CliOutput
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Send all console output to stderr; call once, first thing, when `--json` is given.</summary>
    public static void UseJson()
    {
        AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Out = new AnsiConsoleOutput(Console.Error),
        });
        if (AnsiConsole.Profile.Width <= 0)
        {
            AnsiConsole.Profile.Width = 120;
        }
    }

    public static void WriteJson(JsonObject result) => Console.Out.WriteLine(result.ToJsonString(JsonOptions));

    public static string ToJson(JsonNode node) => node.ToJsonString(JsonOptions);

    /// <summary>The common envelope: <c>{ "command", "ok", "exitCode", ... }</c>.</summary>
    public static JsonObject Envelope(string command, int exitCode) => new()
    {
        ["command"] = command,
        ["ok"] = exitCode == ExitCodes.Ok,
        ["exitCode"] = exitCode,
    };

    public static JsonArray Diagnostics(IEnumerable<SpecDiagnostic> diagnostics) =>
        new(diagnostics.Select(d => (JsonNode)Diagnostic(d)).ToArray());

    public static JsonObject Diagnostic(SpecDiagnostic d)
    {
        var node = new JsonObject { ["code"] = d.Code, ["message"] = d.Message };
        if (d.Path is not null)
        {
            node["path"] = d.Path;
        }

        if (d.Line is not null)
        {
            node["line"] = d.Line;
            node["column"] = d.Column;
        }

        if (d.Suggestion is not null)
        {
            node["suggestion"] = d.Suggestion;
        }

        node["text"] = d.ToString();
        return node;
    }

    public static JsonArray Strings(IEnumerable<string> values) => new(values.Select(v => (JsonNode)JsonValue.Create(v)!).ToArray());

    /// <summary>A red heading and one <c>- error</c> line per diagnostic (the format `apply` has always used).</summary>
    public static void PrintErrors(string? heading, IReadOnlyList<SpecDiagnostic> diagnostics, string? file = null)
    {
        if (heading is not null)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{heading}[/]");
        }

        foreach (var d in diagnostics)
        {
            AnsiConsole.MarkupLineInterpolated($"  [red]- {Located(d, file)}[/]");
        }
    }

    /// <summary>One <c>warning:</c> line per diagnostic.</summary>
    public static void PrintWarnings(IReadOnlyList<SpecDiagnostic> diagnostics, string file)
    {
        foreach (var d in diagnostics)
        {
            AnsiConsole.MarkupLineInterpolated($"  [yellow]warning: {Located(d, file)}[/]");
        }
    }

    /// <summary>
    /// <c>file:line:column</c> first, the form editors and terminals turn into a link. The line is in the
    /// included file when the diagnostic's path starts with one (<c>features/orders.yaml.entities[0]</c>).
    /// </summary>
    private static string Located(SpecDiagnostic d, string? file)
    {
        if (file is null || d.Line is null)
        {
            return d.ToString();
        }

        var included = Regex.Match(d.Path ?? string.Empty, @"^(?<file>.+?\.ya?ml)(\.(?<path>.+))?$", RegexOptions.IgnoreCase);
        var path = included.Success ? (included.Groups["path"].Success ? included.Groups["path"].Value : null) : d.Path;
        return $"{(included.Success ? included.Groups["file"].Value : file)}:{d.Line}:{d.Column}: {d with { Line = null, Path = path }}";
    }
}
