using ArchitectLuna.Cli.Output;
using ArchitectLuna.Mcp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// architect-luna-mcp: the ArchitectLuna MCP server (docs/mcp.md).
//   architect-luna-mcp [--root <folder>]...                      stdio (what Claude Code / Claude Desktop launch)
//   architect-luna-mcp --http [--url http://127.0.0.1:5199] ...  streamable HTTP at <url>/mcp
ServerOptions options;
try
{
    options = ServerOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"architect-luna-mcp: {ex.Message}");
    Console.Error.WriteLine(ServerOptions.Usage);
    return ExitCodes.Usage;
}

if (options.Help)
{
    Console.Error.WriteLine(ServerOptions.Usage);
    return ExitCodes.Ok;
}

if (options.Version)
{
    Console.WriteLine(ToolVersion.Current); // no protocol yet, so stdout is free
    return ExitCodes.Ok;
}

// On stdio, stdout carries the protocol and nothing else: anything the generator prints goes to
// stderr (and into each result's log), never to stdout.
CliOutput.UseJson();
Console.SetOut(Console.Error);

var roots = WorkspaceRoots.From(options.Roots);
Console.Error.WriteLine($"architect-luna-mcp {ToolVersion.Current}: workspace {string.Join(", ", roots.Roots)}");

if (options.Http)
{
    var web = WebApplication.CreateBuilder();
    web.WebHost.UseUrls(options.Url);
    web.Logging.ClearProviders();
    web.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
    web.Logging.SetMinimumLevel(LogLevel.Warning);
    web.Services.AddArchitectLunaMcp(roots).WithHttpTransport();
    var app = web.Build();
    app.MapMcp("/mcp");
    Console.Error.WriteLine($"Listening for MCP clients at {options.Url.TrimEnd('/')}/mcp");
    await app.RunAsync();
    return ExitCodes.Ok;
}

var builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddArchitectLunaMcp(roots).WithStdioServerTransport();
await builder.Build().RunAsync();
return ExitCodes.Ok;
