using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// docs/requirements/003-improvements.md §4: generated output is formatted automatically unless
/// `--no-format` is passed. `dotnet format` is best-effort (never fails the command), so this
/// mainly proves the flag is wired and doesn't itself break scaffolding/generation.
/// </summary>
public sealed class AutoFormattingTests
{
    [Fact]
    [Trait("Category", "EndToEnd")]
    public void NewApi_RunsFormatByDefault_AndStillBuilds()
    {
        var cliDllPath = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var newApi = ProcessRunner.RunCli(cliDllPath, workDir, "new", "api", "FormatDefaultApi", "--adapter", "mediator", "--persistence", "none", "--architecture", "vertical-slice");
            Assert.True(newApi.ExitCode == 0, $"'new api' failed:\n{newApi}");

            var solutionRoot = Path.Combine(workDir, "FormatDefaultApi");
            var build = ProcessRunner.RunDotnetBuild(solutionRoot);
            Assert.True(build.ExitCode == 0, $"build failed after default formatting:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void NewApi_NoFormatFlag_SkipsFormattingAndStillBuilds()
    {
        var cliDllPath = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var newApi = ProcessRunner.RunCli(cliDllPath, workDir, "new", "api", "NoFormatApi", "--adapter", "mediator", "--persistence", "none", "--architecture", "vertical-slice", "--no-format");
            Assert.True(newApi.ExitCode == 0, $"'new api --no-format' failed:\n{newApi}");

            var solutionRoot = Path.Combine(workDir, "NoFormatApi");
            var build = ProcessRunner.RunDotnetBuild(solutionRoot);
            Assert.True(build.ExitCode == 0, $"build failed with formatting skipped:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void Generate_NoFormatFlag_IsAccepted()
    {
        var cliDllPath = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var newApi = ProcessRunner.RunCli(cliDllPath, workDir, "new", "api", "GenerateFormatApi", "--adapter", "mediator", "--persistence", "none", "--architecture", "vertical-slice", "--no-format");
            Assert.True(newApi.ExitCode == 0, $"'new api' failed:\n{newApi}");
            var solutionRoot = Path.Combine(workDir, "GenerateFormatApi");

            var addFeature = ProcessRunner.RunCli(cliDllPath, solutionRoot, "add", "feature", "Invoices");
            Assert.True(addFeature.ExitCode == 0, $"'add feature' failed:\n{addFeature}");

            var addEntity = ProcessRunner.RunCli(cliDllPath, solutionRoot, "add", "entity", "Invoices", "Invoice", "--field", "AmountCents:long");
            Assert.True(addEntity.ExitCode == 0, $"'add entity' failed:\n{addEntity}");

            var generate = ProcessRunner.RunCli(cliDllPath, solutionRoot, "generate", "--no-format");
            Assert.True(generate.ExitCode == 0, $"'generate --no-format' failed:\n{generate}");

            var build = ProcessRunner.RunDotnetBuild(solutionRoot);
            Assert.True(build.ExitCode == 0, $"build failed after generate --no-format:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    /// <summary>
    /// Both solution formats: `--solution-format sln` creates a classic .sln, formatting finds it
    /// (it used to look only for {name}.sln, so .NET 10's default .slnx was never formatted), the
    /// Dockerfile restores the file that actually exists, and the solution builds.
    /// </summary>
    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("sln")]
    [InlineData("slnx")]
    public void NewApi_EitherSolutionFormat_IsFormattedAndBuilds(string solutionFormat)
    {
        var cliDllPath = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var name = "Format" + solutionFormat.ToUpperInvariant() + "Api";
            var newApi = ProcessRunner.RunCli(cliDllPath, workDir, "new", "api", name, "--adapter", "mediator", "--persistence", "in-memory", "--architecture", "vertical-slice", "--solution-format", solutionFormat);
            Assert.True(newApi.ExitCode == 0, $"'new api --solution-format {solutionFormat}' failed:\n{newApi}");
            Assert.DoesNotContain("'dotnet format' failed", newApi.ToString());
            Assert.DoesNotContain("'dotnet format' was skipped", newApi.ToString());

            var solutionRoot = Path.Combine(workDir, name);
            var solutionFile = $"{name}.{solutionFormat}";
            Assert.True(File.Exists(Path.Combine(solutionRoot, solutionFile)), $"expected {solutionFile}");
            Assert.Contains($"RUN dotnet restore \"{solutionFile}\"", File.ReadAllText(Path.Combine(solutionRoot, "Dockerfile")));

            var build = ProcessRunner.RunDotnetBuild(solutionRoot);
            Assert.True(build.ExitCode == 0, $"build failed:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }
}

