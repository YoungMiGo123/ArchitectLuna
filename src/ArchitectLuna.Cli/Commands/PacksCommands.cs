using System.ComponentModel;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Packs;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public class PacksJsonSettings : CommandSettings
{
    [CommandOption("--json")]
    [Description("Print one JSON result on stdout.")]
    [DefaultValue(false)]
    public bool Json { get; init; }
}

/// <summary>`packs list`: the packs this solution uses, the built-in one first, and whether each matches .architect/packs.lock.</summary>
public sealed class PacksListCommand : Command<PacksJsonSettings>
{
    protected override int Execute(CommandContext context, PacksJsonSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Json)
        {
            CliOutput.UseJson();
        }

        if (!WorkspaceGuard.TryLocateModelPath(out var modelPath))
        {
            return ExitCodes.InvalidSpec;
        }

        var result = PackOperations.List(Path.GetDirectoryName(Path.GetDirectoryName(modelPath))!);
        if (settings.Json)
        {
            CliOutput.WriteJson(PackOperations.ListJson(result));
            return result.ExitCode;
        }

        foreach (var error in result.Errors)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{error}[/]");
        }

        foreach (var pack in result.Packs)
        {
            var entry = pack.Entry;
            AnsiConsole.MarkupLineInterpolated($"[bold]{entry.Id} {entry.Version}[/]  {entry.Source}  {Core.Packs.PackHash.Short(entry.ContentHash)}  ({pack.LockStatus})");
            foreach (var (label, items) in new[] { ("overrides", pack.Overrides), ("fills", pack.Fills), ("adds", pack.Adds) })
            {
                if (items.Count > 0)
                {
                    AnsiConsole.MarkupLineInterpolated($"  {label}: {string.Join(", ", items)}");
                }
            }
        }

        return result.ExitCode;
    }
}

public sealed class PacksUpdateSettings : PacksJsonSettings
{
    [CommandArgument(0, "[id]")]
    [Description("Only these packs (default: all). A URL pack named here is downloaded again.")]
    public string[] Ids { get; init; } = Array.Empty<string>();
}

/// <summary>`packs update`: accept pack changes on purpose by rewriting .architect/packs.lock.</summary>
public sealed class PacksUpdateCommand : Command<PacksUpdateSettings>
{
    protected override int Execute(CommandContext context, PacksUpdateSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Json)
        {
            CliOutput.UseJson();
        }

        if (!WorkspaceGuard.TryLocateModelPath(out var modelPath))
        {
            return ExitCodes.InvalidSpec;
        }

        var result = PackOperations.Update(Path.GetDirectoryName(Path.GetDirectoryName(modelPath))!, settings.Ids);
        if (settings.Json)
        {
            var json = CliOutput.Envelope("packs update", result.ExitCode);
            json["changes"] = new System.Text.Json.Nodes.JsonArray(result.Changes.Select(c => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
            {
                ["id"] = c.Id,
                ["kind"] = c.Kind,
                ["before"] = c.Before,
                ["after"] = c.After,
            }).ToArray());
            json["errors"] = CliOutput.Strings(result.Errors);
            CliOutput.WriteJson(json);
            return result.ExitCode;
        }

        foreach (var error in result.Errors)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{error}[/]");
        }

        if (result.ExitCode == ExitCodes.Ok)
        {
            AnsiConsole.MarkupLine(result.Changes.Count == 0
                ? "[green].architect/packs.lock already matches the packs.[/]"
                : "[green]Updated .architect/packs.lock:[/]");
            foreach (var change in result.Changes)
            {
                AnsiConsole.MarkupLineInterpolated($"  {change.Describe()}");
            }

            if (result.Changes.Count > 0)
            {
                AnsiConsole.MarkupLine("Run 'architect-luna apply <spec>' (or 'generate') to regenerate with them.");
            }
        }

        return result.ExitCode;
    }
}

public sealed class PacksPackSettings : PacksJsonSettings
{
    [CommandArgument(0, "<folder>")]
    [Description("The pack folder (the one with pack.yaml).")]
    public required string Folder { get; init; }

    [CommandOption("-o|--output")]
    [Description("Where to write the archive and its .sha256 (default: the current folder).")]
    public string? Output { get; init; }

    [CommandOption("--format")]
    [Description("zip (default: any web server, S3, Azure Blob Storage) or nupkg (a NuGet package for any feed; the pack goes in architect-pack/).")]
    [DefaultValue("zip")]
    public string Format { get; init; } = "zip";

    [CommandOption("--package-id")]
    [Description("With --format nupkg: the NuGet package id (default: the pack id with '/' as '.', e.g. acme.house-rules).")]
    public string? PackageId { get; init; }

    public override ValidationResult Validate() =>
        Format is "zip" or "nupkg" ? ValidationResult.Success() : ValidationResult.Error("--format is zip or nupkg.");
}

/// <summary>`packs pack`: zip a pack folder, ready to put on any web server or release page, with its SHA-256.</summary>
public sealed class PacksPackCommand : Command<PacksPackSettings>
{
    protected override int Execute(CommandContext context, PacksPackSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Json)
        {
            CliOutput.UseJson();
        }

        var format = settings.Format == "nupkg" ? PackOperations.Format.Nupkg : PackOperations.Format.Zip;
        var result = PackOperations.Pack(settings.Folder, settings.Output, format, settings.PackageId);
        if (settings.Json)
        {
            var json = CliOutput.Envelope("packs pack", result.ExitCode);
            json["id"] = result.Id;
            json["version"] = result.Version;
            json["archive"] = result.ArchivePath;
            json["sha256"] = result.Sha256;
            json["packageId"] = result.PackageId;
            json["errors"] = CliOutput.Strings(result.Errors);
            CliOutput.WriteJson(json);
            return result.ExitCode;
        }

        if (result.ExitCode != ExitCodes.Ok)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{settings.Folder} can't be packed:[/]");
            foreach (var error in result.Errors)
            {
                AnsiConsole.MarkupLineInterpolated($"  [red]- {error}[/]");
            }

            return result.ExitCode;
        }

        AnsiConsole.MarkupLineInterpolated($"[green]Wrote {result.ArchivePath} ({result.Id} {result.Version}).[/]");
        AnsiConsole.MarkupLineInterpolated($"SHA-256: {result.Sha256}");
        if (format == PackOperations.Format.Nupkg)
        {
            AnsiConsole.MarkupLine("Push it to any NuGet feed ('dotnet nuget push'), then in the spec:");
            AnsiConsole.MarkupLineInterpolated($"  packs:\n    - source: nuget:{result.PackageId}\n      version: {result.Version}\n      feed: <feed address or nuget.config source name>");
            return ExitCodes.Ok;
        }

        AnsiConsole.MarkupLine("Put it on any web server, release page, S3 bucket or Azure Blob container, then in the spec:");
        AnsiConsole.MarkupLineInterpolated($"  packs:\n    - source: https://<host>/{Path.GetFileName(result.ArchivePath!)}   (or s3://<bucket>/..., azblob://<account>/<container>/...)\n      sha256: {result.Sha256}");
        return ExitCodes.Ok;
    }
}

public sealed class PacksCheckSettings : PacksJsonSettings
{
    [CommandArgument(0, "<folder>")]
    [Description("The pack folder (the one with pack.yaml).")]
    public required string Folder { get; init; }

    [CommandOption("-s|--spec <SPEC>")]
    [Description("A fixture spec that uses the pack: validated and rendered with it in memory. Repeat for more.")]
    public string[] Specs { get; init; } = Array.Empty<string>();

    [CommandOption("--previous <SOURCE>")]
    [Description("The version published before (a folder, or a source such as nuget:acme.saga@1.2.0 or https://.../acme-saga-1.2.0.zip): says whether this version number fits the change.")]
    public string? Previous { get; init; }

    [CommandOption("--feed <FEED>")]
    [Description("With --previous nuget:<id>@<version>: the feed it was published to (an address, a nuget.config source name or a folder). Default: nuget.org.")]
    public string? Feed { get; init; }
}

/// <summary>`packs check`: a pack's build and test step, before it is packed and published.</summary>
public sealed class PacksCheckCommand : Command<PacksCheckSettings>
{
    protected override int Execute(CommandContext context, PacksCheckSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Json)
        {
            CliOutput.UseJson();
        }

        var result = PackCheck.Run(settings.Folder, settings.Specs, settings.Previous, settings.Feed);
        if (settings.Json)
        {
            var json = CliOutput.Envelope("packs check", result.ExitCode);
            json["id"] = result.Id;
            json["version"] = result.Version;
            json["neededVersion"] = result.NeededVersion;
            json["lines"] = CliOutput.Strings(result.Lines);
            json["errors"] = CliOutput.Strings(result.Errors);
            CliOutput.WriteJson(json);
            return result.ExitCode;
        }

        foreach (var line in result.Lines)
        {
            AnsiConsole.MarkupLineInterpolated($"{line}");
        }

        if (result.Errors.Count > 0)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{settings.Folder} isn't ready to publish:[/]");
            foreach (var error in result.Errors)
            {
                AnsiConsole.MarkupLineInterpolated($"  [red]- {error}[/]");
            }

            return result.ExitCode;
        }

        AnsiConsole.MarkupLineInterpolated($"[green]{result.Id} {result.Version} is ready: architect-luna packs pack {settings.Folder} --format nupkg (or zip).[/]");
        return ExitCodes.Ok;
    }
}
