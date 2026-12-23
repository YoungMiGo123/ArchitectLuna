using System.Diagnostics;
using ArchitectLuna.Cli.Adapters;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// Scaffolds a brand-new API solution for `new api`. Shells out to the real `dotnet` CLI for
/// .sln creation and project registration; package references are pinned per target framework
/// (<see cref="TargetFrameworks"/>) and written straight into each .csproj
/// (<see cref="AddPackages"/>), then restored once.
///
/// Produces a solution that compiles and runs immediately, in either layout:
/// <see cref="SolutionLayout.VerticalSlice"/> (one Api project, features live inside it) or
/// <see cref="SolutionLayout.CleanArchitecture"/> (Api/Application/Domain/Infrastructure as four
/// real projects, dependency rule pointing inward — Request/Response DTOs live in a `Contracts/`
/// subfolder of each Application feature slice, not a separate project) — both get the full production
/// foundation (<see cref="FoundationFiles"/>): Result pattern, user-context and
/// date/time abstractions, correlation-ID + exception middleware, Serilog request logging,
/// Swagger, health checks, DI/endpoint/middleware extension methods, Docker, docs, and test
/// projects, so there's nothing left to bolt on by hand before the first `generate` run.
/// </summary>
public static class SolutionScaffolder
{
    public static string Scaffold(string parentDirectory, string solutionName, string adapterName, string persistenceName = "in-memory", SolutionLayout layout = SolutionLayout.CleanArchitecture, ApiStyle apiStyle = ApiStyle.MinimalApi, bool format = true, DatabaseApplyMode applyMode = DatabaseApplyMode.Manual, string targetFramework = TargetFrameworks.Default, SolutionFormat solutionFormat = SolutionFormat.Slnx)
    {
        if (!TargetFrameworks.IsSupported(targetFramework))
        {
            throw new InvalidOperationException($"Unsupported target framework '{targetFramework}'. Supported: {string.Join(", ", TargetFrameworks.Supported)}.");
        }

        var root = Path.Combine(parentDirectory, solutionName);
        if (Directory.Exists(root))
        {
            throw new InvalidOperationException($"Directory '{root}' already exists.");
        }

        var persistenceProvider = PersistenceRegistry.ParseProvider(persistenceName);
        var adapter = AdapterRegistry.Resolve(adapterName);
        var persistence = PersistenceRegistry.Resolve(persistenceName);

        Directory.CreateDirectory(root);
        RunDotnet(root, "new", "sln", "-n", solutionName, "--format", solutionFormat == SolutionFormat.Sln ? "sln" : "slnx");
        var solutionFile = SolutionFiles.Find(root, solutionName) ?? SolutionFiles.FileName(solutionName, solutionFormat);
        File.WriteAllText(Path.Combine(root, "Directory.Build.props"), ProjectFiles.DirectoryBuildProps(targetFramework));

        var solutionProjects = new List<string>();
        var (apiCsprojRelative, context) = layout == SolutionLayout.CleanArchitecture
            ? ScaffoldCleanArchitecture(root, solutionName, adapterName, adapter, persistence, applyMode, targetFramework, solutionProjects)
            : ScaffoldVerticalSlice(root, solutionName, adapterName, adapter, persistence, applyMode, targetFramework, solutionProjects);
        var hasMigrations = InfrastructureFiles.NeedsConnectionString(persistenceProvider);
        context = context with
        {
            MessagingIntegration = MessagingIntegration.Applies(adapterName, persistenceProvider),
            MigrationsProjectRoot = hasMigrations ? MigrationsFiles.ProjectRoot(solutionName) : null,
        };

        // The production foundation: Result pattern, abstractions, middleware, and
        // the extension methods Program.cs is built from. Scaffold-time only — `generate` never
        // rewrites these.
        WriteGeneratedFiles(root, FoundationFiles.BuildAll(context, adapterName, apiStyle));

        // So a fresh scaffold compiles before the first `generate`: AddInfrastructure already
        // references the DbContext/store type as soon as persistence is configured, so it must
        // already exist (with zero DbSets — `generate` re-renders it with real ones once entities
        // are added).
        WriteGeneratedFiles(root, persistence.GenerateSolutionPersistence(context, Array.Empty<EntityReference>(), applyMode));

        if (hasMigrations)
        {
            WriteGeneratedFiles(root, MigrationsFiles.BuildAll(context, persistenceProvider, targetFramework));
            solutionProjects.Add(MigrationsFiles.Csproj(solutionName));
        }

        // .NET Aspire: an AppHost that starts the Api with its database and the dashboard (docs/plans/011).
        WriteGeneratedFiles(root, AspireFiles.BuildAll(solutionName, persistenceProvider, targetFramework));
        solutionProjects.Add(AspireFiles.AppHostCsproj(solutionName));

        File.WriteAllText(Path.Combine(root, "Dockerfile"), InfrastructureFiles.Dockerfile(solutionName, solutionFile, targetFramework, hasMigrations));
        File.WriteAllText(Path.Combine(root, "docker-compose.yml"), InfrastructureFiles.DockerCompose(solutionName, persistenceProvider));
        File.WriteAllText(Path.Combine(root, ".gitignore"), InfrastructureFiles.GitIgnoreContent);
        File.WriteAllText(Path.Combine(root, ".editorconfig"), InfrastructureFiles.EditorConfig());
        File.WriteAllText(Path.Combine(root, "README.md"), SolutionReadme.Build(new SolutionReadme.Settings(solutionName, adapterName, persistenceName, layout, apiStyle, applyMode, targetFramework, Path.GetFileName(solutionFile))));
        File.WriteAllText(Path.Combine(root, "AGENTS.md"), AgentFiles.AgentsMd(solutionName, adapterName, persistenceName, layout, Path.GetFileName(solutionFile)));
        File.WriteAllText(Path.Combine(root, "CLAUDE.md"), AgentFiles.ClaudeMd);

        Directory.CreateDirectory(Path.Combine(root, "docs"));
        File.WriteAllText(Path.Combine(root, "docs", "architecture.md"), InfrastructureFiles.ArchitectureDoc(solutionName, adapterName, persistenceName, layout));
        File.WriteAllText(Path.Combine(root, "docs", "local-development.md"), InfrastructureFiles.LocalDevelopmentDoc(solutionName, persistenceProvider));

        Directory.CreateDirectory(Path.Combine(root, ".architect"));
        var model = new ArchitectModel
        {
            ApiVersion = SolutionSpec.DefaultApiVersion,
            SolutionName = solutionName,
            Namespace = solutionName,
            Adapter = adapterName,
            Persistence = persistenceProvider,
            Database = new DatabaseSettings { ApplyMode = applyMode, MigrationsProject = hasMigrations },
            Layout = layout,
            ApiStyle = apiStyle,
            Features = new List<FeatureModel>(),
        };
        ModelSerializer.Save(Path.Combine(root, ".architect", "model.yaml"), model);
        ManifestStore.Save(Path.Combine(root, ".architect", "manifest.json"), new GenerationManifest());

        if (layout == SolutionLayout.CleanArchitecture)
        {
            solutionProjects.Add(TestProjectScaffolder.CreateApplicationTests(root, solutionName, Path.Combine("src", $"{solutionName}.Application", $"{solutionName}.Application.csproj"), targetFramework));
            solutionProjects.Add(TestProjectScaffolder.CreateInfrastructureTests(root, solutionName, Path.Combine("src", $"{solutionName}.Infrastructure", $"{solutionName}.Infrastructure.csproj"), targetFramework));
        }

        solutionProjects.Add(TestProjectScaffolder.CreateApiTests(root, solutionName, apiCsprojRelative, adapterName, persistenceProvider, targetFramework));

        // One `dotnet sln add` for every project, in the order they were created (the order a
        // classic .sln lists them in), instead of one process per project.
        Timings.Step("add projects to the solution", () => AddToSolution(root, solutionProjects.ToArray()));

        if (format)
        {
            TryRunDotnetFormat(root, solutionName);
        }

        return root;
    }

    /// <summary>
    /// Best-effort `dotnet format` over the whole solution. Never throws: a formatting failure
    /// (e.g. `dotnet format` unavailable, or a transient restore issue) must not fail scaffolding
    /// or generation, since the files it would have reformatted are already valid, buildable
    /// output — formatting is a polish step, not a correctness gate.
    /// </summary>
    /// <summary>`dotnet format` is best-effort; it must never be able to hang `new api`/`generate`.</summary>
    private static readonly TimeSpan FormatTimeout = TimeSpan.FromMinutes(3);

    internal static void TryRunDotnetFormat(string root, string solutionName)
    {
        var solutionFile = SolutionFiles.Find(root, solutionName);
        if (solutionFile is null)
        {
            Console.Error.WriteLine($"Warning: 'dotnet format' was skipped: no {solutionName}.slnx or {solutionName}.sln found in '{root}'.");
            return;
        }

        try
        {
            // Restore once, then format without its own implicit restore.
            Restore(root, solutionFile);
            RunDotnet(root, FormatTimeout, "format", solutionFile, "--no-restore", "--verbosity", "quiet");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Warning: 'dotnet format' failed and was skipped: {ex.Message}");
        }
    }

    /// <summary>
    /// `dotnet sln add` for one or more projects, in one process. <c>--include-references false</c>
    /// because the scaffolder registers every project explicitly: newer .NET 10 SDKs (10.0.4xx)
    /// also add a project's referenced projects by default and then fail with "Solution folder
    /// 'src' already contains a project with the filename ..." when, e.g., a test project
    /// references the Api project that is already in the solution.
    /// </summary>
    internal static void AddToSolution(string root, params string[] projectPaths) =>
        RunDotnet(root, new[] { "sln", "add" }.Concat(projectPaths).Concat(new[] { "--include-references", "false" }).ToArray());

    /// <summary>
    /// Adds pinned <c>PackageReference</c>s to a freshly written .csproj by editing the file
    /// directly, producing exactly what `dotnet add package --version` writes (one ItemGroup,
    /// sorted by package id, asset metadata on development-dependency packages) — but without
    /// the full NuGet restore `dotnet add package` runs for every single package, which made a
    /// scaffold spend most of its time restoring the same graph over and over. The solution is
    /// restored once, later (before formatting, or by the first build).
    /// </summary>
    internal static void AddPackages(string csprojPath, IEnumerable<string> packages, string targetFramework)
    {
        var content = File.ReadAllText(csprojPath);
        File.WriteAllText(csprojPath, ProjectFiles.WithPackageReferences(content, packages, targetFramework));
    }

    /// <summary>
    /// One `dotnet restore` of the whole solution. Scaffolding no longer restores package by
    /// package, so anything that needs restored projects (formatting) restores once up front and
    /// then runs with --no-restore.
    /// </summary>
    internal static void Restore(string root, string solutionFile) =>
        RunDotnet(root, "restore", solutionFile);

    /// <summary>
    /// Writes scaffold-time files (foundation, empty persistence) in parallel. These are new files
    /// in a new folder, so order doesn't matter; a path listed twice is written in order so the
    /// last one wins, exactly as a sequential loop would.
    /// </summary>
    private static void WriteGeneratedFiles(string root, IReadOnlyList<GeneratedFile> files)
    {
        static void WriteOne(string root, GeneratedFile file)
        {
            var fullPath = Path.Combine(root, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, file.Content);
        }

        var groups = files.GroupBy(f => f.RelativePath, StringComparer.Ordinal).ToList();
        Parallel.ForEach(groups, new ParallelOptions { MaxDegreeOfParallelism = GenerationRunner.WriteParallelism }, group =>
        {
            foreach (var file in group)
            {
                WriteOne(root, file);
            }
        });
    }

    private static (string ApiCsprojRelative, GenerationContext Context) ScaffoldVerticalSlice(string root, string solutionName, string adapterName, IFrameworkAdapter adapter, IPersistenceGenerator persistence, DatabaseApplyMode applyMode, string targetFramework, List<string> solutionProjects)
    {
        var apiProjectRelative = Path.Combine("src", $"{solutionName}.Api");
        var apiProjectDir = Path.Combine(root, apiProjectRelative);
        Directory.CreateDirectory(apiProjectDir);

        var context = GenerationContext.ForVerticalSlice(solutionName, $"src/{solutionName}.Api");

        var csprojPath = Path.Combine(apiProjectDir, $"{solutionName}.Api.csproj");
        File.WriteAllText(csprojPath, ProjectFiles.WebProject());
        WriteApiProjectFiles(apiProjectDir, context, adapterName, PersistenceRegistry.ParseProvider(persistence.Name));

        var apiCsprojRelative = Path.Combine(apiProjectRelative, $"{solutionName}.Api.csproj");
        solutionProjects.Add(apiCsprojRelative);
        AddPackages(csprojPath, adapter.RequiredPackages.Concat(persistence.RequiredPackages).Concat(MessagingIntegration.Packages(adapterName, PersistenceRegistry.ParseProvider(persistence.Name))).Concat(SharedApiPackages), targetFramework);

        return (apiCsprojRelative, context);
    }

    private static (string ApiCsprojRelative, GenerationContext Context) ScaffoldCleanArchitecture(string root, string solutionName, string adapterName, IFrameworkAdapter adapter, IPersistenceGenerator persistence, DatabaseApplyMode applyMode, string targetFramework, List<string> solutionProjects)
    {
        var apiRelative = $"src/{solutionName}.Api";
        var applicationRelative = $"src/{solutionName}.Application";
        var domainRelative = $"src/{solutionName}.Domain";
        var infrastructureRelative = $"src/{solutionName}.Infrastructure";

        var context = GenerationContext.ForCleanArchitecture(solutionName, apiRelative, applicationRelative, domainRelative, infrastructureRelative);

        var domainDir = Path.Combine(root, domainRelative);
        Directory.CreateDirectory(domainDir);
        var domainCsprojPath = Path.Combine(domainDir, $"{solutionName}.Domain.csproj");
        File.WriteAllText(domainCsprojPath, ProjectFiles.ClassLibrary());

        var applicationDir = Path.Combine(root, applicationRelative);
        Directory.CreateDirectory(applicationDir);
        var applicationCsprojPath = Path.Combine(applicationDir, $"{solutionName}.Application.csproj");
        File.WriteAllText(applicationCsprojPath, ProjectFiles.ClassLibrary(new[]
        {
            $"../{solutionName}.Domain/{solutionName}.Domain.csproj",
        }));

        var infrastructureDir = Path.Combine(root, infrastructureRelative);
        Directory.CreateDirectory(infrastructureDir);
        var infrastructureCsprojPath = Path.Combine(infrastructureDir, $"{solutionName}.Infrastructure.csproj");
        File.WriteAllText(infrastructureCsprojPath, ProjectFiles.ClassLibrary(new[]
        {
            $"../{solutionName}.Application/{solutionName}.Application.csproj",
            $"../{solutionName}.Domain/{solutionName}.Domain.csproj",
        }));

        var apiDir = Path.Combine(root, apiRelative);
        Directory.CreateDirectory(apiDir);
        var apiCsprojPath = Path.Combine(apiDir, $"{solutionName}.Api.csproj");
        File.WriteAllText(apiCsprojPath, ProjectFiles.WebProject(new[]
        {
            $"../{solutionName}.Application/{solutionName}.Application.csproj",
            $"../{solutionName}.Infrastructure/{solutionName}.Infrastructure.csproj",
        }));
        WriteApiProjectFiles(apiDir, context, adapterName, PersistenceRegistry.ParseProvider(persistence.Name));

        foreach (var (relative, csprojPath) in new[]
        {
            (domainRelative, domainCsprojPath),
            (applicationRelative, applicationCsprojPath),
            (infrastructureRelative, infrastructureCsprojPath),
            (apiRelative, apiCsprojPath),
        })
        {
            solutionProjects.Add(Path.Combine(relative, Path.GetFileName(csprojPath)));
        }

        AddPackages(applicationCsprojPath, adapter.RequiredPackages.Concat(persistence.ApplicationRequiredPackages), targetFramework);

        // Class libraries don't get the web SDK's implicit framework reference, so the generated
        // AddInfrastructure extension (IServiceCollection/IConfiguration) needs the abstractions
        // explicitly — persistence packages happen to bring them for EF Core/Marten, but the
        // `none`/`in-memory` providers reference no packages at all.
        AddPackages(infrastructureCsprojPath, persistence.RequiredPackages.Concat(MessagingIntegration.Packages(adapterName, PersistenceRegistry.ParseProvider(persistence.Name))).Concat(ClassLibraryExtensionPackages), targetFramework);

        AddPackages(apiCsprojPath, SharedApiPackages, targetFramework);

        return (Path.Combine(apiRelative, $"{solutionName}.Api.csproj"), context);
    }

    /// <summary>Packages every Api project needs regardless of adapter/persistence/layout: Swagger, structured logging, OpenTelemetry, HTTP resilience.</summary>
    public static readonly IReadOnlyList<string> SharedApiPackages = new[]
    {
        "Swashbuckle.AspNetCore",
        "Serilog.AspNetCore",
        "Serilog.Sinks.Console",
        "OpenTelemetry.Exporter.OpenTelemetryProtocol",
        "OpenTelemetry.Extensions.Hosting",
        "OpenTelemetry.Instrumentation.AspNetCore",
        "OpenTelemetry.Instrumentation.Http",
        "OpenTelemetry.Instrumentation.Runtime",
        "Microsoft.Extensions.Http.Resilience",
    };

    /// <summary>What a plain class library needs to declare IServiceCollection/IConfiguration extension methods.</summary>
    public static readonly IReadOnlyList<string> ClassLibraryExtensionPackages = new[]
    {
        "Microsoft.Extensions.DependencyInjection.Abstractions",
        "Microsoft.Extensions.Configuration.Abstractions",
    };

    private static void WriteApiProjectFiles(string apiProjectDir, GenerationContext context, string adapterName, PersistenceProvider persistenceProvider)
    {
        File.WriteAllText(Path.Combine(apiProjectDir, "Program.cs"), ProgramCsBuilder.BuildProgramCs(context, adapterName, persistenceProvider));

        var propertiesDir = Path.Combine(apiProjectDir, "Properties");
        Directory.CreateDirectory(propertiesDir);
        File.WriteAllText(Path.Combine(propertiesDir, "launchSettings.json"), InfrastructureFiles.LaunchSettings(context.RootNamespace));

        File.WriteAllText(Path.Combine(apiProjectDir, "appsettings.json"), InfrastructureFiles.AppSettings);
        File.WriteAllText(Path.Combine(apiProjectDir, "appsettings.Development.json"), InfrastructureFiles.AppSettingsDevelopment(context.RootNamespace, persistenceProvider));
    }

    internal static string RunDotnet(string workingDirectory, params string[] arguments) =>
        RunDotnet(workingDirectory, timeout: null, arguments);

    /// <summary>
    /// Runs `dotnet` with the given arguments and throws if it exits non-zero. stdout/stderr are
    /// drained concurrently (reading one to the end before the other can deadlock once the child
    /// fills the other pipe), stdin is closed so a child can never sit waiting on input, and an
    /// optional <paramref name="timeout"/> kills the whole process tree instead of hanging the CLI.
    /// </summary>
    /// <returns>What it wrote to stdout and stderr.</returns>
    internal static string RunDotnet(string workingDirectory, TimeSpan? timeout, params string[] arguments)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            UseShellExecute = false,
        };

        // A reusable MSBuild node outlives the command that started it and keeps the redirected
        // output pipes open, so reading them "to the end" would wait until the node times out.
        psi.Environment["MSBUILDDISABLENODEREUSE"] = "1";

        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        var stopwatch = Stopwatch.StartNew();
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start 'dotnet' process.");
        process.StandardInput.Close();

        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        if (timeout is { } limit && !process.WaitForExit(limit))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // best effort
            }

            throw new TimeoutException($"'dotnet {string.Join(' ', arguments)}' did not finish within {limit.TotalMinutes:0.#} minute(s) and was stopped.");
        }

        process.WaitForExit();
        var stdout = stdoutTask.GetAwaiter().GetResult();
        var stderr = stderrTask.GetAwaiter().GetResult();
        Timings.Report($"dotnet {string.Join(' ', arguments)}", stopwatch.Elapsed);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"'dotnet {string.Join(' ', arguments)}' failed with exit code {process.ExitCode}.\n{stdout}\n{stderr}");
        }

        return stdout + "\n" + stderr;
    }
}
