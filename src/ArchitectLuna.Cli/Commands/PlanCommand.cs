using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class PlanCommandSettings : SpecTargetSettings
{
}

/// <summary>
/// Dry run of `apply`: what it would create or update, the changes, the endpoints, the files it
/// would create or delete, and whether it would stop. Writes nothing; exits with the code `apply`
/// would exit with, so 0 means "safe to apply".
/// </summary>
public sealed class PlanCommand : Command<PlanCommandSettings>
{
    protected override int Execute(CommandContext context, PlanCommandSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Json)
        {
            CliOutput.UseJson();
        }

        return Run(settings.Spec, settings.Output, settings.AllowRemovals, settings.Json, settings.Locked);
    }

    public static int Run(string spec, string? output, bool allowRemovals, bool json, bool locked = false)
    {
        var assessment = SpecApplier.Assess(spec, output, allowRemovals, locked);
        var files = SpecPlanner.Files(assessment);
        var endpoints = SpecPlanner.Endpoints(assessment);
        if (json)
        {
            CliOutput.WriteJson(SpecReports.PlanJson(assessment, files, endpoints));
        }
        else
        {
            SpecReports.PrintPlan(assessment, files, endpoints, allowRemovals);
        }

        return files?.RenderError is not null && assessment.CanProceed ? ExitCodes.Failed : assessment.ExitCode;
    }
}
