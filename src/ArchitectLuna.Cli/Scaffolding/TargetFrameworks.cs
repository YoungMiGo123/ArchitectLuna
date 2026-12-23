using System.Diagnostics;
using System.Text.RegularExpressions;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// The .NET versions a scaffolded solution can target, and the exact NuGet package version every
/// scaffolded project gets for each of them. .NET 10 is the floor and the default.
///
/// Every <c>dotnet add package</c> the scaffolder runs is pinned through <see cref="PackageVersion"/>.
/// Unpinned adds resolve "latest", which silently breaks the moment a package's newest release
/// drops support for the target framework (Microsoft.AspNetCore.Mvc.Testing 11.x is net11.0-only,
/// so an unpinned `new api` on .NET 10 failed outright). Pinning also makes a scaffold
/// reproducible: the same CLI version always produces the same package graph.
///
/// Adding a .NET version = one new entry in <see cref="Catalog"/> (plus the CI matrix). Adding a
/// package to an adapter/persistence provider = one line per framework here; a package with no
/// pin fails fast with an explicit error instead of quietly resolving "latest".
/// </summary>
public static class TargetFrameworks
{
    public const string Default = "net10.0";

    private static readonly IReadOnlyDictionary<string, string> Net10 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        // Adapters
        // Mediator (MIT) replaced MediatR, whose 13+ releases need a commercial licence.
        ["Mediator.Abstractions"] = "3.0.2",
        ["Mediator.SourceGenerator"] = "3.0.2",
        ["WolverineFx"] = "7.3.0",
        ["WolverineFx.RuntimeCompilation"] = "7.3.0",
        // Wolverine at the database level (plan 012), added only for wolverine + a database provider.
        ["WolverineFx.EntityFrameworkCore"] = "7.3.0",
        ["WolverineFx.Postgresql"] = "7.3.0",
        ["WolverineFx.SqlServer"] = "7.3.0",
        ["WolverineFx.Marten"] = "7.3.0",
        ["WolverineFx.FluentValidation"] = "7.3.0",
        ["FluentValidation"] = "12.2.0",
        ["FluentValidation.DependencyInjectionExtensions"] = "12.2.0",

        // Persistence
        ["Microsoft.EntityFrameworkCore"] = "10.0.16",
        ["Microsoft.EntityFrameworkCore.Relational"] = "10.0.16",
        ["Microsoft.EntityFrameworkCore.SqlServer"] = "10.0.16",
        ["Microsoft.EntityFrameworkCore.Design"] = "10.0.16",
        ["Npgsql.EntityFrameworkCore.PostgreSQL"] = "10.0.4",
        ["Marten"] = "10.6.0",
        // The Migrations project: grate runs the SQL files (Marten); dotnet-ef is a local tool (EF Core).
        ["grate.postgresql"] = "2.3.0",
        ["dotnet-ef"] = "10.0.16",
        ["Microsoft.Extensions.Hosting"] = "10.0.16",
        ["Microsoft.Extensions.Diagnostics.HealthChecks"] = "10.0.16",
        ["Microsoft.Extensions.Hosting.Abstractions"] = "10.0.16",

        // Shared Api / class-library plumbing
        ["Swashbuckle.AspNetCore"] = "11.0.1",
        ["Serilog.AspNetCore"] = "10.0.0",
        ["Serilog.Sinks.Console"] = "6.1.2",
        // 11.x on purpose, even for net10.0 (both ship a net10.0 build): Marten 10.6's graph pulls
        // Microsoft.Extensions.Logging.Abstractions 11.x, which needs DependencyInjection.Abstractions
        // >= 11, so an explicit 10.x pin here is a NU1605 downgrade error in Clean Architecture's
        // Infrastructure project. A higher explicit version is always safe for the EF Core graph.
        ["Microsoft.Extensions.DependencyInjection.Abstractions"] = "11.0.1",
        ["Microsoft.Extensions.Configuration.Abstractions"] = "11.0.1",

        // .NET Aspire: the AppHost project every solution gets (AspireFiles).
        // Aspire 17 supports net10.0 and later, so these pins hold for every framework above.
        ["Aspire.Hosting.AppHost"] = "17.0.2",
        ["Aspire.Hosting.Dotnet"] = "17.0.2",
        ["Aspire.Hosting.PostgreSQL"] = "17.0.2",
        ["Aspire.Hosting.SqlServer"] = "17.0.2",
        // Aspire.Hosting 17.0.2 brings YamlDotNet 18.1.0 (high-severity advisory, NU1903).
        ["YamlDotNet"] = "18.1.2",
        // Aspire.Hosting.SqlServer 17.0.2 brings Microsoft.Bcl.Cryptography 10.0.15 (NU1903).
        ["Microsoft.Bcl.Cryptography"] = "10.0.16",

        // Api: OpenTelemetry and HTTP resilience
        ["Microsoft.Extensions.Http.Resilience"] = "10.11.1",
        ["OpenTelemetry.Exporter.OpenTelemetryProtocol"] = "1.22.0",
        ["OpenTelemetry.Extensions.Hosting"] = "1.22.0",
        ["OpenTelemetry.Instrumentation.AspNetCore"] = "1.22.0",
        ["OpenTelemetry.Instrumentation.Http"] = "1.22.0",
        ["OpenTelemetry.Instrumentation.Runtime"] = "1.22.0",

        // Test projects
        ["Microsoft.NET.Test.Sdk"] = "18.13.0",
        ["xunit"] = "2.9.3",
        ["xunit.runner.visualstudio"] = "4.0.2",
        ["Microsoft.AspNetCore.Mvc.Testing"] = "10.0.16",
    };

    private static readonly IReadOnlyDictionary<string, string> Net11 = new Dictionary<string, string>(Net10, StringComparer.OrdinalIgnoreCase)
    {
        ["Microsoft.EntityFrameworkCore"] = "11.0.1",
        ["Microsoft.EntityFrameworkCore.Relational"] = "11.0.1",
        ["Microsoft.EntityFrameworkCore.SqlServer"] = "11.0.1",
        ["Microsoft.EntityFrameworkCore.Design"] = "11.0.1",
        ["Npgsql.EntityFrameworkCore.PostgreSQL"] = "11.0.0",
        ["dotnet-ef"] = "11.0.1",
        ["Microsoft.Extensions.Hosting"] = "11.0.1",
        ["Microsoft.Extensions.Diagnostics.HealthChecks"] = "11.0.1",
        ["Microsoft.Extensions.Hosting.Abstractions"] = "11.0.1",
        ["Serilog.AspNetCore"] = "11.0.1",
        ["Microsoft.Extensions.DependencyInjection.Abstractions"] = "11.0.1",
        ["Microsoft.Extensions.Configuration.Abstractions"] = "11.0.1",
        ["Microsoft.AspNetCore.Mvc.Testing"] = "11.0.1",
        ["Microsoft.Extensions.Http.Resilience"] = "11.1.0",
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Catalog =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["net10.0"] = Net10,
            ["net11.0"] = Net11,
        };

    /// <summary>
    /// Packages whose nuspec sets developmentDependency=true. `dotnet add package` gives these
    /// IncludeAssets/PrivateAssets metadata; <see cref="ProjectFiles.WithPackageReferences"/> writes
    /// the same, so a scaffold's .csproj files match what `dotnet add package` produced. Check a new
    /// package's nuspec when adding it to the catalog.
    /// </summary>
    private static readonly HashSet<string> DevelopmentDependencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "Mediator.SourceGenerator",
        "Microsoft.EntityFrameworkCore.Design",
        "xunit.runner.visualstudio",
    };

    public static bool IsDevelopmentDependency(string package) => DevelopmentDependencies.Contains(package);

    /// <summary>
    /// Packages a framework already ships in its shared framework. .NET 11's SDK prunes them and warns
    /// (NU1510) about every reference to them, so they aren't added there (docs/plans/017, gap 9). .NET 10
    /// still needs them: Marten's graph wants the 11.x versions there (see the comment in the catalog).
    /// </summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> InBox = new Dictionary<string, IReadOnlySet<string>>(StringComparer.OrdinalIgnoreCase)
    {
        ["net11.0"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Microsoft.Extensions.Configuration.Abstractions",
            "Microsoft.Extensions.DependencyInjection.Abstractions",
            "Microsoft.Extensions.Hosting.Abstractions",
        },
    };

    public static bool IsInBox(string framework, string package) =>
        InBox.TryGetValue(framework, out var packages) && packages.Contains(package);

    public static IReadOnlyList<string> Supported { get; } = Catalog.Keys.OrderBy(k => MajorVersion(k)).ToList();

    public static bool IsSupported(string framework) => Catalog.ContainsKey(framework);

    /// <summary>"net10.0" → 10.</summary>
    public static int MajorVersion(string framework)
    {
        var match = Regex.Match(framework, @"^net(?<major>\d+)\.0$", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            throw new InvalidOperationException($"'{framework}' is not a .NET target framework moniker like 'net10.0'.");
        }

        return int.Parse(match.Groups["major"].Value);
    }

    /// <summary>Docker image tag for the framework's SDK/runtime images: "net10.0" → "10.0".</summary>
    public static string DockerTag(string framework) => $"{MajorVersion(framework)}.0";

    public static string PackageVersion(string framework, string package)
    {
        if (!Catalog.TryGetValue(framework, out var versions))
        {
            throw new InvalidOperationException(
                $"Unsupported target framework '{framework}'. Supported: {string.Join(", ", Supported)}.");
        }

        if (!versions.TryGetValue(package, out var version))
        {
            throw new InvalidOperationException(
                $"Package '{package}' has no pinned version for {framework}. Add it to TargetFrameworks in ArchitectLuna.Cli/Scaffolding/TargetFrameworks.cs.");
        }

        return version;
    }

    /// <summary>Every package id pinned for <paramref name="framework"/> — used by tests to prove each adapter/provider package is covered.</summary>
    public static IReadOnlyCollection<string> PinnedPackages(string framework) =>
        Catalog.TryGetValue(framework, out var versions) ? versions.Keys.ToList() : Array.Empty<string>();

    /// <summary>
    /// Fails fast with a readable message when the installed .NET SDKs can't build
    /// <paramref name="framework"/>, instead of letting the first `dotnet add package` fail
    /// halfway through a scaffold. Returns null when an SDK of that major version (or newer) is
    /// installed, or when the SDK list can't be read (never blocks on a probe failure).
    /// </summary>
    public static string? MissingSdkError(string framework)
    {
        var required = MajorVersion(framework);
        IReadOnlyList<int> installed;
        try
        {
            installed = InstalledSdkMajors();
        }
        catch
        {
            return null;
        }

        if (installed.Count == 0 || installed.Any(major => major >= required))
        {
            return null;
        }

        return $"Targeting {framework} needs the .NET {required} SDK or newer, but the newest installed SDK is .NET {installed.Max()}. " +
               $"Install the .NET {required} SDK, or pick a framework you have with --framework ({string.Join(", ", Supported.Where(f => MajorVersion(f) <= installed.Max()))}).";
    }

    private static IReadOnlyList<int> InstalledSdkMajors()
    {
        var psi = new ProcessStartInfo("dotnet", "--list-sdks")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start 'dotnet --list-sdks'.");
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        return Regex.Matches(output, @"^(?<major>\d+)\.\d+\.\d+", RegexOptions.Multiline)
            .Select(m => int.Parse(m.Groups["major"].Value))
            .ToList();
    }
}
