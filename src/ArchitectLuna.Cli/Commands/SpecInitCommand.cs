using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Spec;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class SpecInitCommandSettings : CommandSettings
{
    [CommandArgument(0, "[path]")]
    [Description("Where to write the spec (default: architect.yaml in the current folder).")]
    public string? Path { get; init; }

    [CommandOption("-n|--solution")]
    [Description("Solution name, a C# name such as BillingService (default: from the folder name).")]
    public string? Solution { get; init; }

    [CommandOption("--adapter")]
    [Description("mediator (default) or wolverine.")]
    public string? Adapter { get; init; }

    [CommandOption("--persistence")]
    [Description("in-memory (default), none, efcore-postgres, efcore-sqlserver or marten.")]
    public string? Persistence { get; init; }

    [CommandOption("--architecture")]
    [Description("clean-architecture (default) or vertical-slice.")]
    public string? Architecture { get; init; }

    [CommandOption("--api-style")]
    [Description("minimal-api (default) or controllers.")]
    public string? ApiStyle { get; init; }

    [CommandOption("--framework")]
    [Description("net10.0 (default) or net11.0. The .NET SDK for it must be installed to apply the spec.")]
    public string? Framework { get; init; }

    [CommandOption("--force")]
    [Description("Overwrite the file if it already exists.")]
    [DefaultValue(false)]
    public bool Force { get; init; }

    [CommandOption("--no-schema")]
    [Description("Don't write architect-luna.spec.schema.json next to the spec.")]
    [DefaultValue(false)]
    public bool NoSchema { get; init; }
}

/// <summary>
/// Writes a commented starter spec (every option listed with its valid values), an example feature
/// in a file of its own, plus the JSON Schema next to it, so an editor autocompletes it from the first keystroke.
/// </summary>
public sealed partial class SpecInitCommand : Command<SpecInitCommandSettings>
{
    protected override int Execute(CommandContext context, SpecInitCommandSettings settings, CancellationToken cancellationToken)
    {
        var target = System.IO.Path.GetFullPath(settings.Path ?? "architect.yaml");
        if (File.Exists(target) && !settings.Force)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]'{target}' already exists. Use --force to overwrite it.[/]");
            return ExitCodes.Refused;
        }

        var solution = settings.Solution ?? SolutionNameFrom(System.IO.Path.GetDirectoryName(target)!);
        var text = Starter(solution, settings.Adapter, settings.Persistence, settings.Architecture, settings.ApiStyle, writeSchemaHint: !settings.NoSchema, framework: settings.Framework);

        // Never write a starter that doesn't load: a bad option value fails here with the loader's message.
        var loaded = CheckStarter(text);
        if (!loaded.Success)
        {
            CliOutput.PrintErrors("These options aren't valid:", loaded.Diagnostics);
            return ExitCodes.Usage;
        }

        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
        File.WriteAllText(target, text);

        // The example only goes into a new features folder: never next to (or over) someone's own files.
        var features = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(target)!, FeaturesFolder);
        var writeExample = !Directory.Exists(features);
        if (writeExample)
        {
            Directory.CreateDirectory(features);
            File.WriteAllText(System.IO.Path.Combine(features, ExampleFeatureFile), ExampleFeature);
        }

        if (!settings.NoSchema)
        {
            SpecExportCommand.WriteSchemaNextTo(target);
        }

        var name = System.IO.Path.GetFileName(target);
        AnsiConsole.MarkupLineInterpolated($"[green]Wrote {target}[/]{(writeExample ? $" and {FeaturesFolder}/{ExampleFeatureFile}, an example" : string.Empty)}. Put one feature per file in {FeaturesFolder}/, then:");
        AnsiConsole.MarkupLineInterpolated($"  architect-luna validate {name}   # check it");
        AnsiConsole.MarkupLineInterpolated($"  architect-luna plan {name}       # see what apply would do");
        AnsiConsole.MarkupLineInterpolated($"  architect-luna apply {name}      # build the solution");
        return ExitCodes.Ok;
    }

    /// <summary>A starter spec: options with their valid values in comments, features included from a folder.</summary>
    public static string Starter(string solution, string? adapter, string? persistence, string? architecture, string? apiStyle, bool writeSchemaHint, string? framework = null)
    {
        var v = SpecApplier.Vocabulary;
        string Values(SpecOption option) => string.Join(" | ", option.Allowed);
        var sb = new StringBuilder();
        if (writeSchemaHint)
        {
            sb.AppendLine(SpecSchema.EditorHint());
        }

        sb.AppendLine($"# Spec for {solution}. Check it:  architect-luna validate <this file>");
        sb.AppendLine("# Preview:  architect-luna plan <this file>     Build/update:  architect-luna apply <this file>");
        sb.AppendLine("# Every key is explained by 'architect-luna guide'. The settings below are fixed once the");
        sb.AppendLine("# solution exists (apiVersion and database.applyMode can change); features can change any time.");
        sb.AppendLine($"solution: {solution}");
        sb.AppendLine($"adapter: {adapter ?? v.Adapter.Default,-24}# {Values(v.Adapter)}");
        sb.AppendLine($"persistence: {persistence ?? v.Persistence.Default,-20}# {Values(v.Persistence)}");
        sb.AppendLine($"architecture: {architecture ?? SpecVocabulary.Architecture.Default,-19}# {Values(SpecVocabulary.Architecture)}");
        sb.AppendLine($"apiStyle: {apiStyle ?? SpecVocabulary.ApiStyle.Default,-23}# {Values(SpecVocabulary.ApiStyle)}");
        sb.AppendLine($"apiVersion: {SolutionSpec.DefaultApiVersion,-21}# in every route: /api/v1/... (or none)");
        sb.AppendLine($"framework: {framework ?? v.Framework.Default,-22}# {Values(v.Framework)}");
        sb.AppendLine($"solutionFormat: {v.SolutionFormat.Default,-17}# {Values(v.SolutionFormat)}");
        sb.AppendLine("database:");
        sb.AppendLine($"  applyMode: {SpecVocabulary.DatabaseApplyMode.Default,-20}# {Values(SpecVocabulary.DatabaseApplyMode)}");
        sb.AppendLine();
        sb.AppendLine("# One file per feature, in features/ (or features/<module>/). A folder means every .yaml file under it.");
        sb.AppendLine("include:");
        sb.AppendLine($"  - {FeaturesFolder}");
        return sb.ToString();
    }

    public const string FeaturesFolder = "features";

    public const string ExampleFeatureFile = "orders.yaml";

    /// <summary>The example feature that goes with <see cref="Starter"/>, a file of its own in features/.</summary>
    public const string ExampleFeature =
        """
        # One feature: entities, commands and queries under /api/v1/orders.
        # Add  module: Sales  to group it with others (Features/Sales/, /api/v1/sales/orders).
        name: Orders
        entities:
          # Each entity gets Create, Update, Delete, GetById and a paged GetAll. An Id is added for you.
          - name: Order
            fields:
              - CustomerId: Guid            # shorthand  Name: Type
              - name: TotalCents            # long form, when a field needs validation rules
                type: long
                rules: [GreaterThan(0)]
              - Notes: string?              # ? makes a field optional
              - name: CancelledAt           # set by CancelOrder below; Create and Update can't change it
                type: DateTimeOffset?
                readOnly: true
        commands:                           # bespoke only; CRUD comes from the entity
          - name: CancelOrder
            kind: update                    # create (POST) | update (PUT, gets an Id) | delete (DELETE) | action (POST, stores nothing)
            fields:
              - Reason: string
            returns: Order                  # an entity, or a list of fields; the Id when left out
        queries:
          - name: FindOrdersByCustomer
            params:
              - CustomerId: Guid
            returns: Order                  # an entity, or a list of fields
            paged: true                     # or  collection: true ; leave out for a single result

        """;

    /// <summary>
    /// Checks a starter's option values. Its include folder doesn't exist yet, so that is swapped for
    /// an empty feature list.
    /// </summary>
    public static SpecLoadResult CheckStarter(string starter) =>
        SpecLoader.Load(starter[..starter.LastIndexOf("include:", StringComparison.Ordinal)], SpecApplier.Vocabulary);

    /// <summary>A C# solution name from a folder name (<c>billing-service</c> → <c>BillingService</c>).</summary>
    public static string SolutionNameFrom(string folder)
    {
        var parts = NonWord().Split(System.IO.Path.GetFileName(folder.TrimEnd(System.IO.Path.DirectorySeparatorChar)))
            .Where(p => p.Length > 0)
            .Select(p => char.ToUpperInvariant(p[0]) + p[1..]);
        var name = string.Concat(parts);
        return name.Length == 0 || char.IsDigit(name[0]) ? "MyService" : name;
    }

    [GeneratedRegex("[^A-Za-z0-9]+")]
    private static partial Regex NonWord();
}
