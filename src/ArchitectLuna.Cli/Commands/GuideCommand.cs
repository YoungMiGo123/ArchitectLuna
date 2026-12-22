using Spectre.Console.Cli;

namespace ArchitectLuna.Cli.Commands;

public sealed class GuideCommandSettings : CommandSettings
{
}

/// <summary>
/// Prints the usage guide (Markdown) shipped inside the tool, so a person or an agent with only
/// the installed CLI can learn the spec format, the workflow and the guardrails.
/// </summary>
public sealed class GuideCommand : Command<GuideCommandSettings>
{
    public const string ResourceName = "ArchitectLuna.Cli.Guide.architect-luna-guide.md";

    public static string Text()
    {
        using var stream = typeof(GuideCommand).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded guide '{ResourceName}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    protected override int Execute(CommandContext context, GuideCommandSettings settings, CancellationToken cancellationToken)
    {
        Console.Out.Write(Text());
        return 0;
    }
}
