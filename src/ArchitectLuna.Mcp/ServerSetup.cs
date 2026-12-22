using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;

namespace ArchitectLuna.Mcp;

/// <summary>Command-line options for architect-luna-mcp.</summary>
public sealed record ServerOptions(IReadOnlyList<string> Roots, bool Http, string Url, bool Help, bool Version)
{
    public const string DefaultUrl = "http://127.0.0.1:5199";

    public static string ServerVersion { get; } =
        typeof(ServerOptions).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public const string Usage = """
        Usage: architect-luna-mcp [--root <folder>]... [--http [--url <url>]]

          --root <folder>  A folder the server may read specs from and write solutions into.
                           Repeat for more. Default: ARCHITECT_LUNA_MCP_ROOTS, else the current folder.
          --http           Serve streamable HTTP at <url>/mcp instead of stdio.
          --url <url>      Address for --http (default http://127.0.0.1:5199).
          --version        Print the version.

        Docs: docs/mcp.md in https://github.com/YoungMiGo123/ArchitectLuna
        """;

    public static ServerOptions Parse(IReadOnlyList<string> args)
    {
        var roots = new List<string>();
        var http = false;
        var url = DefaultUrl;
        var help = false;
        var version = false;
        for (var i = 0; i < args.Count; i++)
        {
            string Value() => i + 1 < args.Count ? args[++i] : throw new ArgumentException($"{args[i]} needs a value.");
            switch (args[i])
            {
                case "--root":
                    roots.Add(Value());
                    break;
                case "--http":
                    http = true;
                    break;
                case "--url":
                    url = Value();
                    break;
                case "-h" or "--help":
                    help = true;
                    break;
                case "--version":
                    version = true;
                    break;
                default:
                    throw new ArgumentException($"Unknown option '{args[i]}'.");
            }
        }

        return new ServerOptions(roots, http, url, help, version);
    }
}

public static class ServerSetup
{
    public const string Instructions = """
        ArchitectLuna turns one YAML spec file into a complete .NET API solution (projects, entities
        with full CRUD, validation, endpoints, persistence, tests, Docker, docs) and keeps it up to
        date when the spec changes.

        Workflow: get_guide (once) -> init_spec or write_spec -> validate_spec until ok ->
        plan (writes nothing) -> apply -> build_solution. Every result is JSON with ok, exitCode
        (0 ok, 1 invalid spec, 2 refused for safety, 3 failed while running, 64 bad input) and
        errors[] (code, message, path, line, column, suggestion), and warnings[] in the same shape.

        Guardrails: never pass allowRemovals unless the person asked to remove those things (show
        them plan with allowRemovals first). Don't hand-edit generated code outside protected
        regions; change the spec. Paths must be inside the server's workspace folders.
        """;

    /// <summary>The MCP server with ArchitectLuna's tools and resources; the caller adds a transport.</summary>
    public static IMcpServerBuilder AddArchitectLunaMcp(this IServiceCollection services, WorkspaceRoots roots)
    {
        services.AddSingleton(roots);
        services.AddSingleton<ArchitectLunaService>();
        return services
            .AddMcpServer(o =>
            {
                o.ServerInfo = new Implementation { Name = "architect-luna", Title = "ArchitectLuna", Version = ServerOptions.ServerVersion };
                o.ServerInstructions = Instructions;
            })
            .WithTools<ArchitectLunaTools>()
            .WithResources<ArchitectLunaResources>();
    }
}
