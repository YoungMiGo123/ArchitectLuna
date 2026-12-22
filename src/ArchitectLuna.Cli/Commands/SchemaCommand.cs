using System.ComponentModel;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Spec;
using Spectre.Console;
using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class SchemaCommandSettings : CommandSettings
{
    [CommandOption("-o|--output")]
    [Description("Write the schema to this file instead of printing it.")]
    public string? Output { get; init; }
}

/// <summary>Prints (or writes) the JSON Schema for spec files, built from the definition the loader uses.</summary>
public sealed class SchemaCommand : Command<SchemaCommandSettings>
{
    protected override int Execute(CommandContext context, SchemaCommandSettings settings, CancellationToken cancellationToken)
    {
        var schema = SpecSchema.Build(SpecApplier.Vocabulary);
        if (settings.Output is null)
        {
            Console.Out.Write(schema);
            return 0;
        }

        var target = Path.GetFullPath(settings.Output);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, schema);
        AnsiConsole.MarkupLineInterpolated($"[green]Wrote {target}.[/] Point a spec at it with this first line:");
        Console.Out.WriteLine(SpecSchema.EditorHint("./" + Path.GetFileName(target))); // unwrapped, so it copies cleanly
        return 0;
    }
}
