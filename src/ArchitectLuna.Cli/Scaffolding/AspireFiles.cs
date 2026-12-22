using System.Security.Cryptography;
using System.Text;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;

namespace ArchitectLuna.Cli.Scaffolding;

/// <summary>
/// The .NET Aspire AppHost every scaffolded solution gets (docs/plans/011-aspire-apphost-and-solution-readme.md):
/// <c>dotnet run --project src/{Solution}.AppHost</c> starts the Aspire dashboard, the database the
/// persistence provider needs (as a container) and the Api, with the Api's
/// <c>ConnectionStrings:Default</c> handed over by Aspire, not read from appsettings. There is no
/// ServiceDefaults project: telemetry, resilience and health checks are the Api's own extension
/// methods (<see cref="FoundationFiles"/>).
/// Pure: returns <see cref="GeneratedFile"/>s and package versions from <see cref="TargetFrameworks"/>;
/// <see cref="SolutionScaffolder"/> writes them once at scaffold time (they are the team's to edit
/// afterwards, like Program.cs). The project file is written with its package references in place
/// rather than through <c>dotnet add package</c>, so it costs no extra process launches.
/// </summary>
public static class AspireFiles
{
    public static string AppHostProjectName(string solutionName) => $"{solutionName}.AppHost";

    /// <summary>Solution-relative path of the AppHost .csproj, as `dotnet sln add` wants it.</summary>
    public static string AppHostCsproj(string solutionName) =>
        $"src/{AppHostProjectName(solutionName)}/{AppHostProjectName(solutionName)}.csproj";

    /// <summary>Aspire hosting integration package for the database a provider needs, or null when it needs none.</summary>
    public static string? DatabaseHostingPackage(PersistenceProvider provider) => provider switch
    {
        PersistenceProvider.EfCorePostgres or PersistenceProvider.Marten => "Aspire.Hosting.PostgreSQL",
        PersistenceProvider.EfCoreSqlServer => "Aspire.Hosting.SqlServer",
        _ => null,
    };

    /// <summary>Every package the AppHost project references for <paramref name="provider"/>.</summary>
    public static IReadOnlyList<string> AppHostPackages(PersistenceProvider provider)
    {
        var packages = new List<string> { "Aspire.Hosting.AppHost", "Aspire.Hosting.Dotnet" };
        if (DatabaseHostingPackage(provider) is { } database)
        {
            packages.Add(database);
        }

        // Aspire.Hosting 17.0.2 depends on YamlDotNet 18.1.0, and Aspire.Hosting.SqlServer on
        // Microsoft.Bcl.Cryptography 10.0.15, both with known high-severity advisories (NU1903);
        // explicit references lift them to the patched releases.
        packages.Add("YamlDotNet");
        if (provider == PersistenceProvider.EfCoreSqlServer)
        {
            packages.Add("Microsoft.Bcl.Cryptography");
        }
        return packages;
    }

    /// <summary>Name of the database Aspire creates: matches docker-compose.yml.</summary>
    public static string DatabaseName(string solutionName, PersistenceProvider provider) =>
        provider == PersistenceProvider.EfCoreSqlServer ? solutionName : solutionName.ToLowerInvariant();

    public static IReadOnlyList<GeneratedFile> BuildAll(string solutionName, PersistenceProvider provider, string targetFramework = TargetFrameworks.Default)
    {
        var appHost = $"src/{AppHostProjectName(solutionName)}";
        return new[]
        {
            new GeneratedFile(AppHostCsproj(solutionName), AppHostProject(solutionName, provider, targetFramework)),
            new GeneratedFile($"{appHost}/AppHost.cs", AppHostProgram(solutionName, provider)),
            new GeneratedFile($"{appHost}/appsettings.json", AppHostAppSettings(provider)),
            new GeneratedFile($"{appHost}/appsettings.Development.json", AppHostAppSettingsDevelopment),
            new GeneratedFile($"{appHost}/Properties/launchSettings.json", AppHostLaunchSettings(solutionName)),
        };
    }

    public static string AppHostProject(string solutionName, PersistenceProvider provider, string targetFramework = TargetFrameworks.Default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<Project Sdk=\"Microsoft.NET.Sdk\">");
        sb.AppendLine();
        sb.AppendLine("  <PropertyGroup>");
        sb.AppendLine("    <OutputType>Exe</OutputType>");
        // Aspire keeps generated values (and the dashboard's keys) in user secrets; a stable id
        // per solution means a database volume keeps working across runs.
        sb.AppendLine($"    <UserSecretsId>{UserSecretsId(solutionName)}</UserSecretsId>");
        sb.AppendLine("  </PropertyGroup>");
        sb.AppendLine();
        sb.AppendLine("  <ItemGroup>");
        foreach (var package in AppHostPackages(provider))
        {
            sb.AppendLine($"    <PackageReference Include=\"{package}\" Version=\"{TargetFrameworks.PackageVersion(targetFramework, package)}\" />");
        }

        sb.AppendLine("  </ItemGroup>");
        sb.AppendLine();
        sb.Append("</Project>");
        return sb.ToString();
    }

    public static string AppHostProgram(string solutionName, PersistenceProvider provider)
    {
        var apiProject = $"../{solutionName}.Api/{solutionName}.Api.csproj";
        var sb = new StringBuilder();
        sb.AppendLine("// Starts everything this API needs to run locally, plus the Aspire dashboard:");
        sb.AppendLine($"//   dotnet run --project src/{AppHostProjectName(solutionName)}");
        sb.AppendLine("// Written once by ArchitectLuna; yours to extend (caches, queues, other services).");
        sb.AppendLine("var builder = DistributedApplication.CreateBuilder(args);");
        sb.AppendLine();

        var hasDatabase = DatabaseHostingPackage(provider) is not null;
        if (hasDatabase)
        {
            var isSqlServer = provider == PersistenceProvider.EfCoreSqlServer;
            var serverResource = isSqlServer ? "sqlserver" : "postgres";
            var addServer = isSqlServer ? "AddSqlServer" : "AddPostgres";
            var engine = isSqlServer ? "SQL Server" : "PostgreSQL";
            sb.AppendLine($"// {engine} in a container, published on localhost:{LocalPorts.For(solutionName).Database} with the development password from");
            sb.AppendLine("// appsettings.json (Parameters section). It is the same one docker-compose.yml and the Api's");
            sb.AppendLine("// appsettings.Development.json use, so one connection string works for both. Data is kept in a Docker volume.");
            sb.AppendLine($"var databasePassword = builder.AddParameter(\"db-password\", secret: true);");
            sb.AppendLine($"var databaseServer = builder.{addServer}(\"{serverResource}\", password: databasePassword, port: {LocalPorts.For(solutionName).Database})");
            sb.AppendLine("    .WithDataVolume();");
            sb.AppendLine($"var database = databaseServer.AddDatabase(\"{DatabaseName(solutionName, provider)}\");");
            sb.AppendLine();
            sb.AppendLine("// Brings the schema up to date, then exits; the Api waits for it and never changes the schema itself.");
            sb.AppendLine($"var migrations = builder.AddDotnetProject(\"migrations\", \"../{MigrationsFiles.ProjectName(solutionName)}/{MigrationsFiles.ProjectName(solutionName)}.csproj\")");
            sb.AppendLine("    .WithReference(database, \"Default\")");
            sb.AppendLine("    .WaitFor(database);");
            sb.AppendLine();
            sb.AppendLine("// The Api reads ConnectionStrings:Default; Aspire supplies it from the database above.");
        }

        sb.AppendLine($"builder.AddDotnetProject(\"api\", \"{apiProject}\")");
        if (hasDatabase)
        {
            sb.AppendLine("    .WithReference(database, \"Default\")");
            sb.AppendLine("    .WaitForCompletion(migrations)");
        }

        sb.AppendLine("    .WithHttpHealthCheck(\"/health/ready\")");
        sb.AppendLine("    .WithExternalHttpEndpoints();");
        sb.AppendLine();
        sb.Append("builder.Build().Run();");
        return sb.ToString();
    }

    /// <summary>
    /// Development-only database password, the same as docker-compose.yml's. The AppHost parameter is
    /// "db-password", not Aspire's default "postgres-password": Aspire saves generated values under that
    /// name in the user's secrets, and a saved value would win over appsettings.json.
    /// </summary>
    public static string? DatabasePassword(PersistenceProvider provider) => provider switch
    {
        PersistenceProvider.EfCorePostgres or PersistenceProvider.Marten => "postgres",
        PersistenceProvider.EfCoreSqlServer => "YourStrong!Passw0rd",
        _ => null,
    };

    public static string AppHostAppSettings(PersistenceProvider provider)
    {
        var parameters = DatabasePassword(provider) is { } password
            ? $$"""

                "Parameters": {
                  "db-password": "{{password}}"
                },
              """
            : string.Empty;

        return $$"""
        {{{parameters}}
          "Logging": {
            "LogLevel": {
              "Default": "Information",
              "Microsoft.AspNetCore": "Warning",
              "Aspire.Hosting.Dcp": "Warning"
            }
          }
        }
        """;
    }

    public const string AppHostAppSettingsDevelopment =
        """
        {
          "Logging": {
            "LogLevel": {
              "Default": "Information",
              "Microsoft.AspNetCore": "Warning"
            }
          }
        }
        """;

    /// <summary>
    /// The dashboard's own ports (http profile first, so <c>dotnet run</c> works without a trusted
    /// HTTPS developer certificate). Derived from the solution name, like the Aspire template's
    /// random ports, but stable so the same solution always opens the same dashboard URL.
    /// </summary>
    public static (int Http, int Https, int OtlpHttp, int OtlpHttps, int ResourceHttp, int ResourceHttps) DashboardPorts(string solutionName)
    {
        var offset = LocalPorts.Offset(solutionName);
        return (15000 + offset, 17000 + offset, 19000 + offset, 21000 + offset, 20000 + offset, 22000 + offset);
    }

    public static string AppHostLaunchSettings(string solutionName)
    {
        var ports = DashboardPorts(solutionName);
        return $$"""
        {
          "$schema": "https://json.schemastore.org/launchsettings.json",
          "profiles": {
            "http": {
              "commandName": "Project",
              "dotnetRunMessages": true,
              "launchBrowser": true,
              "applicationUrl": "http://localhost:{{ports.Http}}",
              "environmentVariables": {
                "ASPNETCORE_ENVIRONMENT": "Development",
                "DOTNET_ENVIRONMENT": "Development",
                "ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL": "http://localhost:{{ports.OtlpHttp}}",
                "ASPIRE_RESOURCE_SERVICE_ENDPOINT_URL": "http://localhost:{{ports.ResourceHttp}}",
                "ASPIRE_ALLOW_UNSECURED_TRANSPORT": "true"
              }
            },
            "https": {
              "commandName": "Project",
              "dotnetRunMessages": true,
              "launchBrowser": true,
              "applicationUrl": "https://localhost:{{ports.Https}};http://localhost:{{ports.Http}}",
              "environmentVariables": {
                "ASPNETCORE_ENVIRONMENT": "Development",
                "DOTNET_ENVIRONMENT": "Development",
                "ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL": "https://localhost:{{ports.OtlpHttps}}",
                "ASPIRE_RESOURCE_SERVICE_ENDPOINT_URL": "https://localhost:{{ports.ResourceHttps}}"
              }
            }
          }
        }
        """;
    }

    /// <summary>A GUID derived from the solution name, so output is deterministic and every solution gets its own secrets store.</summary>
    public static string UserSecretsId(string solutionName)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("architect-luna:apphost:" + solutionName)).AsSpan(0, 16).ToArray();
        bytes[7] = (byte)((bytes[7] & 0x0F) | 0x40); // version 4 layout
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80); // RFC 4122 variant
        return new Guid(bytes).ToString();
    }
}
