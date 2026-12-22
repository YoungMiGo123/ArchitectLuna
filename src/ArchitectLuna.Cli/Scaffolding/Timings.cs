using System.Diagnostics;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// Opt-in step timings for diagnosing slow runs: set <c>ARCHITECT_LUNA_TIMINGS=1</c> and every
/// `dotnet` subprocess and major step prints how long it took to stderr. Off by default, so
/// normal output is unchanged.
/// </summary>
public static class Timings
{
    public static bool Enabled { get; } =
        Environment.GetEnvironmentVariable("ARCHITECT_LUNA_TIMINGS") is "1" or "true";

    public static void Report(string step, TimeSpan elapsed)
    {
        if (Enabled)
        {
            Console.Error.WriteLine($"[timing] {elapsed.TotalSeconds,6:0.0}s  {step}");
        }
    }

    /// <summary>Times <paramref name="action"/> as one named step.</summary>
    public static void Step(string step, Action action)
    {
        var stopwatch = Stopwatch.StartNew();
        action();
        Report(step, stopwatch.Elapsed);
    }
}
