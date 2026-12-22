using System.Diagnostics;
using System.Text.RegularExpressions;
using Xunit;

namespace ArchitectLuna.Mcp.Tests;

/// <summary>Plan 015, gap 13: the CLI and the MCP server print one version, set in one file.</summary>
public sealed class VersionTests
{
    [Fact]
    public void BothToolsPrintTheVersionFromTheBuild()
    {
        var source = Path.Combine(RepoRoot(), "src");
        var version = Regex.Match(File.ReadAllText(Path.Combine(source, "Directory.Build.props")), "<Version>(.+)</Version>").Groups[1].Value;

        Assert.Equal(version, Version("architect-luna.dll"));
        Assert.Equal(version, Version("architect-luna-mcp.dll"));
        Assert.All(
            Directory.GetFiles(source, "*.csproj", SearchOption.AllDirectories),
            project => Assert.DoesNotContain("<Version>", File.ReadAllText(project)));
    }

    /// <summary>What the tool prints on stdout.</summary>
    private static string Version(string dll)
    {
        var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, dll));
        start.ArgumentList.Add("--version");
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
        return output.Trim();
    }

    private static string RepoRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "ArchitectLuna.slnx")))
        {
            folder = folder.Parent;
        }

        return folder.FullName;
    }
}
