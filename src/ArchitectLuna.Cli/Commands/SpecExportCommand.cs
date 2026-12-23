using System.ComponentModel;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class SpecExportCommandSettings : CommandSettings
{
    [CommandArgument(0, "[path]")]
    [Description("Where to write the spec (default: architect.yaml in the solution root).")]
    public string? Path { get; init; }

    [CommandOption("--force")]
    [Description("Overwrite the file if it already exists.")]
    [DefaultValue(false)]
    public bool Force { get; init; }

    [CommandOption("--no-schema")]
    [Description("Don't write architect-luna.spec.schema.json next to the spec (and leave out the editor hint).")]
    [DefaultValue(false)]
    public bool NoSchema { get; init; }
}

/// <summary>
/// Writes a spec file describing the current project (see <see cref="SpecExporter"/>), so a
/// solution built with the `add` command chain can be maintained with `apply` from then on.
/// </summary>
public sealed class SpecExportCommand : Command<SpecExportCommandSettings>
{
    protected override int Execute(CommandContext context, SpecExportCommandSettings settings, CancellationToken cancellationToken)
    {
        if (!WorkspaceGuard.TryLocateModelPath(out var modelPath))
        {
            return 1;
        }

        var root = System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(modelPath))!;
        var target = System.IO.Path.GetFullPath(settings.Path ?? System.IO.Path.Combine(root, "architect.yaml"));
        if (File.Exists(target) && !settings.Force)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]'{target}' already exists. Use --force to overwrite it.[/]");
            return 1;
        }

        Export(root, target, writeSchema: !settings.NoSchema);
        AnsiConsole.MarkupLineInterpolated($"[green]Wrote {target}. Run 'architect-luna apply' on it after editing to update the solution.[/]");
        return 0;
    }

    /// <summary>
    /// Writes a spec describing the solution at <paramref name="root"/> to <paramref name="target"/>
    /// (and, with <paramref name="writeSchema"/>, the JSON Schema beside it). Shared by this command
    /// and the MCP server's export_spec tool. Returns the spec text.
    /// </summary>
    public static string Export(string root, string target, bool writeSchema)
    {
        var modelPath = System.IO.Path.Combine(root, ".architect", "model.yaml");
        var model = ModelSerializer.Load(modelPath);
        var solutionFile = SolutionFiles.Find(root, model.SolutionName);
        var spec = SpecExporter.Export(
            model,
            SpecApplier.PersistenceName(model.Persistence),
            SpecApplier.CurrentFramework(root) ?? TargetFrameworks.Default,
            solutionFile is null ? "slnx" : System.IO.Path.GetExtension(solutionFile).TrimStart('.'));
        spec = spec with { Packs = Packs.PackSet.ForSpec(model.Packs, root, System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(target))!) };

        var yaml = SpecWriter.Write(spec, $"Spec for {model.SolutionName}, exported by architect-luna.\nEdit it, check it with 'architect-luna validate {System.IO.Path.GetFileName(target)}', then run 'architect-luna apply {System.IO.Path.GetFileName(target)}' to update the solution.");
        if (writeSchema)
        {
            yaml = SpecSchema.EditorHint() + "\n" + yaml;
            WriteSchemaNextTo(target);
        }

        File.WriteAllText(target, yaml);
        return yaml;
    }

    /// <summary>Writes the JSON Schema beside a spec, where the spec's editor hint points.</summary>
    public static void WriteSchemaNextTo(string specPath) =>
        File.WriteAllText(
            System.IO.Path.Combine(System.IO.Path.GetDirectoryName(specPath)!, SpecSchema.FileName),
            SpecSchema.Build(SpecApplier.Vocabulary));
}
