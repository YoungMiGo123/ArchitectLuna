using System.ComponentModel;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

/// <summary>The spec path and `--json`, shared by validate, plan and apply.</summary>
public class SpecCommandSettings : CommandSettings
{
    [CommandArgument(0, "<spec>")]
    [Description("Path to the solution spec file (YAML), e.g. architect.yaml.")]
    public required string Spec { get; init; }

    [CommandOption("--json")]
    [Description("Print one JSON result on stdout (progress goes to stderr). For agents and scripts. Exit codes: 0 ok, 1 invalid spec, 2 refused for safety, 3 failed while running, 64 bad command line.")]
    [DefaultValue(false)]
    public bool Json { get; init; }
}

public class SpecTargetSettings : SpecCommandSettings
{
    [CommandOption("-o|--output")]
    [Description("Folder to create the solution in (default: the spec file's folder). The solution goes in <output>/<solution>. Not needed when the spec sits inside an existing solution.")]
    public string? Output { get; init; }

    [CommandOption("--allow-removals")]
    [Description("Let the spec remove features, entities, fields, commands or queries. Generated files that are no longer produced are deleted; ones with hand-edited code are copied to .architect/removed/ first.")]
    [DefaultValue(false)]
    public bool AllowRemovals { get; init; }

    [CommandOption("--locked")]
    [Description("For CI: stop when any pack differs from .architect/packs.lock (a changed local pack, a new or removed pack). 'architect-luna packs update' accepts the change on purpose.")]
    [DefaultValue(false)]
    public bool Locked { get; init; }
}

public sealed class ApplyCommandSettings : SpecTargetSettings
{
    [CommandOption("--no-format")]
    [Description("Skip running 'dotnet format' over the solution afterwards (faster).")]
    [DefaultValue(false)]
    public bool NoFormat { get; init; }

    [CommandOption("--dry-run")]
    [Description("Show what apply would do and write nothing (same as 'architect-luna plan').")]
    [DefaultValue(false)]
    public bool DryRun { get; init; }
}

/// <summary>
/// One spec file in, whole solution out: scaffolds (first run), models and generates the
/// solution a spec describes, and brings it up to date when the spec changes. All logic lives in
/// <see cref="SpecApplier"/> and Core's <c>Spec</c> namespace; this command maps options and prints.
/// </summary>
public sealed class ApplyCommand : Command<ApplyCommandSettings>
{
    protected override int Execute(CommandContext context, ApplyCommandSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Json)
        {
            CliOutput.UseJson();
        }

        if (settings.DryRun)
        {
            return PlanCommand.Run(settings.Spec, settings.Output, settings.AllowRemovals, settings.Json, settings.Locked);
        }

        var result = SpecApplier.Apply(new SpecApplier.Options(settings.Spec, settings.Output, settings.AllowRemovals, Format: !settings.NoFormat) { Locked = settings.Locked });
        if (settings.Json)
        {
            CliOutput.WriteJson(SpecReports.ApplyJson(result));
        }
        else
        {
            SpecReports.PrintApply(result);
        }

        return result.ExitCode;
    }
}
