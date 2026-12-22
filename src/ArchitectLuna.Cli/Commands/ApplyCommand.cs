using System.ComponentModel;
using ArchitectLuna.Cli.Scaffolding;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class ApplyCommandSettings : CommandSettings
{
    [CommandArgument(0, "<spec>")]
    [Description("Path to the solution spec file (YAML), e.g. architect.yaml.")]
    public required string Spec { get; init; }

    [CommandOption("-o|--output")]
    [Description("Folder to create the solution in (default: the spec file's folder). The solution goes in <output>/<solution>.")]
    public string? Output { get; init; }

    [CommandOption("--allow-removals")]
    [Description("Let the spec remove features, entities, fields, commands or queries. Generated files that are no longer produced are deleted; ones with hand-edited code are copied to .architect/removed/ first.")]
    [DefaultValue(false)]
    public bool AllowRemovals { get; init; }

    [CommandOption("--no-format")]
    [Description("Skip running 'dotnet format' over the solution afterwards.")]
    [DefaultValue(false)]
    public bool NoFormat { get; init; }
}

/// <summary>
/// One spec file in, whole solution out: scaffolds (first run), models and generates the
/// solution a spec describes, and brings it up to date when the spec changes. All logic lives in
/// <see cref="SpecApplier"/> and Core's <c>Spec</c> namespace; this command only maps options.
/// </summary>
public sealed class ApplyCommand : Command<ApplyCommandSettings>
{
    protected override int Execute(CommandContext context, ApplyCommandSettings settings, CancellationToken cancellationToken) =>
        SpecApplier.Apply(new SpecApplier.Options(settings.Spec, settings.Output, settings.AllowRemovals, Format: !settings.NoFormat));
}
