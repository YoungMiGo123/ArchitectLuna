using ArchitectLuna.Core.Packs;
using ArchitectLuna.Cli.Packs;
using System.ComponentModel;
using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Spec;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class ValidateCommandSettings : SpecCommandSettings
{
    [CommandOption("--endpoints")]
    [Description("Also list the HTTP endpoints the spec produces.")]
    [DefaultValue(false)]
    public bool Endpoints { get; init; }
}

/// <summary>
/// Checks a spec without writing anything and without needing a solution: the file format (every
/// problem with line, column, path, code and a did-you-mean where one exists) and the model it
/// describes (duplicates, route clashes). Also takes one feature file on its own. A missing .NET SDK for the spec's framework is a warning.
/// </summary>
public sealed class ValidateCommand : Command<ValidateCommandSettings>
{
    protected override int Execute(CommandContext context, ValidateCommandSettings settings, CancellationToken cancellationToken)
    {
        if (settings.Json)
        {
            CliOutput.UseJson();
        }

        var result = Validate(settings.Spec);
        if (settings.Json)
        {
            CliOutput.WriteJson(SpecReports.ValidateJson(result));
        }
        else
        {
            SpecReports.PrintValidate(result, settings.Endpoints);
        }

        return result.ExitCode;
    }

    public static SpecReports.ValidateResult Validate(string specPath)
    {
        var fullPath = Path.GetFullPath(specPath);
        SpecReports.ValidateResult Failed(IReadOnlyList<SpecDiagnostic> errors, SolutionSpec? spec = null) =>
            new(fullPath, ExitCodes.InvalidSpec, spec, errors, Array.Empty<SpecDiagnostic>(), Array.Empty<EndpointInfo>(), 0, 0, 0);

        if (!File.Exists(fullPath))
        {
            return Failed(new[] { new SpecDiagnostic(CliErrorCodes.SpecNotFound, $"Spec file '{specPath}' was not found.") });
        }

        SolutionSpec spec;
        SpecSource source;
        var featureFile = SpecLoader.LoadFeature(File.ReadAllText(fullPath), Path.GetFileName(fullPath));
        if (featureFile is { } single)
        {
            if (single.Feature is null)
            {
                return Failed(single.Diagnostics) with { IsFeatureFile = true };
            }

            // Checked as the only feature of a solution with default settings; clashes with other
            // features show up when the spec that includes it is validated.
            source = single.Source;
            spec = SpecLoader.Load("solution: FeatureFile", SpecApplier.Vocabulary).Spec! with { Features = new[] { single.Feature } };
        }
        else
        {
            var loaded = SpecLoader.LoadFile(fullPath, SpecApplier.Vocabulary);
            if (!loaded.Success)
            {
                return Failed(loaded.Diagnostics);
            }

            source = loaded.Source;
            spec = SpecApplier.WithApiVersion(loaded.Spec!, SpecApplier.ResolveRoot(fullPath, loaded.Spec!, null));
        }

        if (featureFile is null && (spec.Packs.Count > 0 || spec.ExtensionUses.Count > 0))
        {
            var root = SpecApplier.ResolveRoot(fullPath, spec, null);
            var (packs, packErrors) = PackSet.Resolve(spec.Packs, Path.GetDirectoryName(fullPath)!, root, PackLock.Load(root));
            if (packs is null)
            {
                return Failed(packErrors.Select(e => new SpecDiagnostic(CliErrorCodes.PackInvalid, e, "spec.packs")).ToList(), spec);
            }

            if (PackElements.Check(spec.ExtensionUses, packs.Catalog.Layers.Select(l => l.Pack).ToList()) is { Count: > 0 } keyErrors)
            {
                return Failed(keyErrors, spec);
            }
        }

        var warnings = SpecWarnings.Check(spec, source).ToList();
        var built = SpecModelBuilder.Build(spec, PersistenceRegistry.ParseProvider(spec.Persistence), isWholeSolution: featureFile is null);
        if (!built.Success)
        {
            return Failed(SpecModelErrors.Locate(built.Errors, spec, source), spec) with { IsFeatureFile = featureFile is not null, Warnings = warnings };
        }

        if (TargetFrameworks.MissingSdkError(spec.Framework) is { } missingSdk)
        {
            warnings.Add(new SpecDiagnostic(CliErrorCodes.SdkMissing, missingSdk, "spec.framework"));
        }

        return new SpecReports.ValidateResult(
            fullPath,
            ExitCodes.Ok,
            spec,
            Array.Empty<SpecDiagnostic>(),
            warnings,
            EndpointList.From(built.Model!),
            spec.Features.Sum(f => f.Entities.Count),
            spec.Features.Sum(f => f.Commands.Count),
            spec.Features.Sum(f => f.Queries.Count))
        {
            IsFeatureFile = featureFile is not null,
            // A feature file doesn't say which solution it belongs to, so all of its handlers are listed.
            HandlersToWrite = SpecPlanner.HandlersToWrite(built.Model, featureFile is null ? SpecApplier.ResolveRoot(fullPath, spec, null) : null),
        };
    }
}
