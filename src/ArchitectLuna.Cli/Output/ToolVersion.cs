namespace ArchitectLuna.Cli.Output;

/// <summary>
/// The version `--version` prints, for the CLI and for the MCP server, which runs this same code. It is
/// <c>Version</c> in src/Directory.Build.props, or what the build was given with <c>-p:Version=</c>.
/// </summary>
public static class ToolVersion
{
    public static string Current { get; } = typeof(ToolVersion).Assembly.GetName().Version!.ToString(3);
}
