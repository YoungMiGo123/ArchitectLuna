using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// The sample gallery (samples/README.md) commits the solutions the tool generated from each
/// sample spec. These tests keep it honest: for every sample, samples/regenerate.sh --check --build
/// regenerates it with the CLI under test in an empty temp folder, compares the result with the
/// committed folder (ignoring only the random project ids of classic .sln files), and builds it.
/// A tool change that alters generated code fails here until the samples are regenerated
/// (samples/regenerate.sh) and the new output is committed, so the diff shows the change's effect.
/// </summary>
public sealed class SampleGalleryTests
{
    public static TheoryData<string> Samples()
    {
        var data = new TheoryData<string>();
        var samples = Path.Combine(CliLocator.LocateRepoRoot(AppContext.BaseDirectory), "samples");
        foreach (var dir in Directory.GetDirectories(samples).OrderBy(d => d, StringComparer.Ordinal))
        {
            data.Add(Path.GetFileName(dir));
        }

        return data;
    }

    [Fact]
    public void EverySampleHasAReadmeAndAnInput()
    {
        var samples = Path.Combine(CliLocator.LocateRepoRoot(AppContext.BaseDirectory), "samples");
        foreach (var dir in Directory.GetDirectories(samples))
        {
            var name = Path.GetFileName(dir);
            Assert.True(File.Exists(Path.Combine(dir, "README.md")), $"samples/{name} has no README.md");
            Assert.True(
                File.Exists(Path.Combine(dir, $"{name}.yaml")) || File.Exists(Path.Combine(dir, "recipe.sh")),
                $"samples/{name} needs {name}.yaml or recipe.sh");
            Assert.Contains($"]({name}/)", File.ReadAllText(Path.Combine(samples, "README.md")));
        }
    }

    [Theory]
    [MemberData(nameof(Samples))]
    [Trait("Category", "EndToEnd")]
    public void Sample_MatchesWhatTheToolGenerates_AndBuilds(string sample)
    {
        if (OperatingSystem.IsWindows())
        {
            // regenerate.sh is a bash script; on Windows run it from Git Bash or WSL instead.
            return;
        }

        var repoRoot = CliLocator.LocateRepoRoot(AppContext.BaseDirectory);
        var cli = CliLocator.ResolveCliDllPath();
        var script = Path.Combine(repoRoot, "samples", "regenerate.sh");

        var result = ProcessRunner.Run(
            "bash",
            new[] { "-c", "ARCHITECTLUNA_CLI_PATH=\"$1\" exec bash \"$2\" --check --build \"$3\"", "_", cli, script, sample },
            repoRoot,
            TimeSpan.FromMinutes(30));

        Assert.True(
            result.ExitCode == 0,
            $"samples/{sample} is out of date or doesn't build. Run 'samples/regenerate.sh {sample}' and review the diff.\n{result}");
    }
}
