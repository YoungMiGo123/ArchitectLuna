using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace ArchitectLuna.EndToEnd.Tests.Infrastructure;

/// <summary>Result of a shelled-out process run: exit code plus captured stdout/stderr for assertion failure messages.</summary>
public sealed partial record ProcessResult(int ExitCode, string StandardOutput, string StandardError)
{
    public override string ToString() =>
        $"exit code {ExitCode}\n--- stdout ---\n{StandardOutput}\n--- stderr ---\n{StandardError}";

    /// <summary>
    /// Stdout+stderr with ANSI escape sequences stripped and all whitespace runs (including line
    /// breaks) collapsed to a single space. Spectre.Console word-wraps markup output to the
    /// detected console width, which differs by environment (e.g. this sandbox vs. a GitHub
    /// Actions runner), and re-emits a color escape sequence (e.g. "\x1b[0m\x1b[38;5;9m") at each
    /// wrap point of a colored line — so a multi-word phrase assertion against the raw output can
    /// flake not just from an inserted line break but from an invisible-looking escape sequence
    /// landing inside the exact phrase being checked (collapsing whitespace alone isn't enough:
    /// the escape bytes themselves aren't whitespace). Assert against this instead of the raw
    /// strings whenever a check spans more than one word.
    /// </summary>
    public string CombinedOutputNormalized()
    {
        var withoutAnsi = AnsiEscapePattern().Replace(StandardOutput + " " + StandardError, string.Empty);
        return WhitespacePattern().Replace(withoutAnsi, " ").Trim();
    }

    [GeneratedRegex(@"\x1B\[[0-9;]*[a-zA-Z]")]
    private static partial Regex AnsiEscapePattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}

/// <summary>Shells out to a process (the built CLI, or `dotnet build`) and captures its result.</summary>
public static class ProcessRunner
{
    // Generous because a Clean Architecture scaffold shells out to ~20 sequential
    // `dotnet add package` calls, each of which round-trips to the NuGet feed even when the
    // package is already in the local cache — on a slow or proxied network that alone can take
    // >10 minutes for the heavier persistence package graphs (Marten, SQL Server).
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(20);

    public static ProcessResult Run(string fileName, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan? timeout = null)
    {
        var psi = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        // Reusable MSBuild nodes (`dotnet build`'s default) outlive the build and inherit its
        // redirected stdout/stderr, so the final WaitForExit() below would block until they idle
        // out (~15 minutes) before the next test could start.
        psi.Environment["MSBUILDDISABLENODEREUSE"] = "1";

        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException($"Failed to start process '{fileName}'.");

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        process.OutputDataReceived += (_, e) => { if (e.Data is not null) stdout.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) stderr.AppendLine(e.Data); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var effectiveTimeout = timeout ?? DefaultTimeout;
        if (!process.WaitForExit((int)effectiveTimeout.TotalMilliseconds))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // best effort
            }

            throw new TimeoutException(
                $"Process '{fileName} {string.Join(' ', arguments)}' in '{workingDirectory}' did not exit within {effectiveTimeout}.\n" +
                $"--- stdout so far ---\n{stdout}\n--- stderr so far ---\n{stderr}");
        }

        // Ensure async output/error handlers have flushed everything before we read the buffers.
        process.WaitForExit();

        return new ProcessResult(process.ExitCode, stdout.ToString(), stderr.ToString());
    }

    /// <summary>Convenience for invoking the architect-luna CLI dll via `dotnet &lt;dll&gt; &lt;args&gt;`.</summary>
    public static ProcessResult RunCli(string cliDllPath, string workingDirectory, params string[] arguments)
    {
        var fullArgs = new List<string> { cliDllPath };
        fullArgs.AddRange(arguments);
        return Run("dotnet", fullArgs, workingDirectory);
    }

    /// <summary>Convenience for `dotnet build` in a given directory.</summary>
    public static ProcessResult RunDotnetBuild(string workingDirectory, TimeSpan? timeout = null) =>
        Run("dotnet", new[] { "build" }, workingDirectory, timeout);
}
