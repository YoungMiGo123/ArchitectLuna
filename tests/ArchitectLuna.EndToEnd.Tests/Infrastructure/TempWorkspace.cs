namespace ArchitectLuna.EndToEnd.Tests.Infrastructure;

/// <summary>
/// Creates and cleans up scratch directories for end-to-end runs. Always rooted under the OS temp
/// directory, never inside the repo, so scaffolded solutions/builds never pollute the working tree.
/// </summary>
public static class TempWorkspace
{
    public static string CreateUnique()
    {
        var path = Path.Combine(Path.GetTempPath(), "architect-luna-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);

        // NuGet reads config from parent folders, so this covers every solution scaffolded below. Without
        // it a private feed in the developer's own NuGet config is queried too, and can hang the restore.
        File.WriteAllText(Path.Combine(path, "nuget.config"), """
            <configuration>
              <packageSources>
                <clear />
                <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
              </packageSources>
            </configuration>
            """);
        return path;
    }

    /// <summary>The solution's whole stored model: .architect/model.yaml plus every feature file.</summary>
    public static string ReadModel(string solutionRoot)
    {
        var architect = Path.Combine(solutionRoot, ".architect");
        var features = Path.Combine(architect, "features");
        var files = new[] { Path.Combine(architect, "model.yaml") }
            .Concat(Directory.Exists(features) ? Directory.GetFiles(features, "*.yaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal) : Array.Empty<string>());
        return string.Join("\n", files.Select(File.ReadAllText));
    }

    /// <summary>
    /// Best-effort recursive delete. Generated solutions include bin/obj output that can briefly
    /// hold file locks (e.g. from an MSBuild node not yet torn down) — swallow failures rather
    /// than letting cleanup itself fail the test after the real assertions already ran.
    /// </summary>
    public static void TryDelete(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // best effort cleanup — do not fail the test over leftover temp files.
        }
    }
}
