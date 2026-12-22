using System.ComponentModel;
using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class NewApiCommandSettings : CommandSettings
{
    [CommandArgument(0, "<name>")]
    public required string Name { get; init; }

    [CommandOption("--adapter")]
    [Description("Backend adapter: mediator (default; the MIT-licensed Mediator library) or wolverine.")]
    [DefaultValue("mediator")]
    public string Adapter { get; init; } = "mediator";

    [CommandOption("--persistence")]
    [Description("Persistence provider: in-memory (default), none, efcore-postgres, efcore-sqlserver, or marten.")]
    [DefaultValue("in-memory")]
    public string Persistence { get; init; } = "in-memory";

    [CommandOption("--architecture")]
    [Description("Solution layout: clean-architecture (default; Api/Application/Domain/Infrastructure projects) or vertical-slice (single Api project, features live inside it).")]
    [DefaultValue("clean-architecture")]
    public string Architecture { get; init; } = "clean-architecture";

    [CommandOption("--no-format")]
    [Description("Skip running 'dotnet format' over the scaffolded solution.")]
    [DefaultValue(false)]
    public bool NoFormat { get; init; }

    [CommandOption("--database-apply-mode")]
    [Description("When database changes are applied: manual (default), on-generate, or on-startup.")]
    [DefaultValue("manual")]
    public string DatabaseApplyMode { get; init; } = "manual";

    [CommandOption("--api-style")]
    [Description("How generated endpoints are hosted: minimal-api (default) or controllers.")]
    [DefaultValue("minimal-api")]
    public string ApiStyle { get; init; } = "minimal-api";

    [CommandOption("--framework")]
    [Description("Target framework for the generated solution: net10.0 (default) or net11.0. .NET 10 is the minimum.")]
    [DefaultValue(TargetFrameworks.Default)]
    public string Framework { get; init; } = TargetFrameworks.Default;

    [CommandOption("--solution-format")]
    [Description("Solution file format: slnx (default, the .NET 10+ format) or sln (classic, for tools that can't read .slnx yet).")]
    [DefaultValue("slnx")]
    public string SolutionFormat { get; init; } = "slnx";
}

public sealed class NewApiCommand : Command<NewApiCommandSettings>
{
    private static readonly string[] KnownArchitectures = { "vertical-slice", "clean-architecture" };
    private static readonly string[] KnownApiStyles = { "minimal-api", "controllers" };

    protected override int Execute(CommandContext context, NewApiCommandSettings settings, CancellationToken cancellationToken)
    {
        if (AdapterRegistry.RetiredMessage(settings.Adapter) is { } retired)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{retired}[/]");
            return 1;
        }

        if (!AdapterRegistry.KnownAdapters.Contains(settings.Adapter))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Unknown adapter '{settings.Adapter}'. Valid values: {string.Join(", ", AdapterRegistry.KnownAdapters)}.[/]");
            return 1;
        }

        if (!PersistenceRegistry.KnownProviders.Contains(settings.Persistence))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Unknown persistence provider '{settings.Persistence}'. Valid values: {string.Join(", ", PersistenceRegistry.KnownProviders)}.[/]");
            return 1;
        }

        if (!KnownArchitectures.Contains(settings.Architecture))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Unknown architecture '{settings.Architecture}'. Valid values: {string.Join(", ", KnownArchitectures)}.[/]");
            return 1;
        }

        if (!KnownApiStyles.Contains(settings.ApiStyle))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Unknown api-style '{settings.ApiStyle}'. Valid values: {string.Join(", ", KnownApiStyles)}.[/]");
            return 1;
        }

        if (!TargetFrameworks.IsSupported(settings.Framework))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Unsupported framework '{settings.Framework}'. Valid values: {string.Join(", ", TargetFrameworks.Supported)}.[/]");
            return 1;
        }

        if (!SolutionFiles.KnownFormats.Contains(settings.SolutionFormat.ToLowerInvariant()))
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Unknown solution format '{settings.SolutionFormat}'. Valid values: {string.Join(", ", SolutionFiles.KnownFormats)}.[/]");
            return 1;
        }

        var missingSdk = TargetFrameworks.MissingSdkError(settings.Framework);
        if (missingSdk is not null)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{missingSdk}[/]");
            return 1;
        }

        Core.Model.DatabaseApplyMode applyMode;
        try
        {
            applyMode = DatabaseApplyModeParser.Parse(settings.DatabaseApplyMode);
        }
        catch (InvalidOperationException ex)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{ex.Message}[/]");
            return 1;
        }

        var layout = settings.Architecture == "clean-architecture" ? SolutionLayout.CleanArchitecture : SolutionLayout.VerticalSlice;
        var apiStyle = settings.ApiStyle == "controllers" ? ApiStyle.Controllers : ApiStyle.MinimalApi;

        var root = SolutionScaffolder.Scaffold(Directory.GetCurrentDirectory(), settings.Name, settings.Adapter, settings.Persistence, layout, apiStyle, format: !settings.NoFormat, applyMode: applyMode, targetFramework: settings.Framework.ToLowerInvariant(), solutionFormat: SolutionFiles.Parse(settings.SolutionFormat));
        AnsiConsole.MarkupLineInterpolated($"[green]Created {settings.Name} at {root} (adapter: {settings.Adapter}, persistence: {settings.Persistence}, architecture: {settings.Architecture}, api-style: {settings.ApiStyle}, database apply mode: {settings.DatabaseApplyMode}, framework: {settings.Framework}, solution format: {settings.SolutionFormat}).[/]");
        return 0;
    }
}
