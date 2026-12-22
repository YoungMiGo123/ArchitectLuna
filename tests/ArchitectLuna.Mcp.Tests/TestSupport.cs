using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace ArchitectLuna.Mcp.Tests;

/// <summary>A unique folder under the system temp folder, deleted on dispose.</summary>
public sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = Directory.CreateTempSubdirectory("architect-luna-mcp-tests-").FullName;
    }

    public string Path { get; }

    public string Combine(params string[] parts) => System.IO.Path.Combine([Path, .. parts]);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // best effort
        }
    }
}

public static class McpTestSupport
{
    /// <summary>The server dll, copied next to these tests by the project reference.</summary>
    public static string ServerDll => System.IO.Path.Combine(AppContext.BaseDirectory, "architect-luna-mcp.dll");

    /// <summary>Starts the real server over stdio, the way Claude Code or Claude Desktop would, with one workspace root.</summary>
    public static Task<McpClient> StartServerAsync(string root, CancellationToken cancellationToken = default) =>
        McpClient.CreateAsync(
            new StdioClientTransport(new StdioClientTransportOptions
            {
                Name = "architect-luna",
                Command = "dotnet",
                Arguments = [ServerDll, "--root", root],
                WorkingDirectory = root,
            }),
            cancellationToken: cancellationToken);

    public static async Task<JsonObject> CallAsync(this McpClient client, string tool, Dictionary<string, object?>? arguments = null)
    {
        var result = await client.CallToolAsync(tool, arguments ?? new Dictionary<string, object?>());
        return Json(result);
    }

    /// <summary>The tool's JSON (from structured content when present, else the text block).</summary>
    public static JsonObject Json(CallToolResult result)
    {
        if (result.StructuredContent is { } structured)
        {
            return JsonNode.Parse(structured.GetRawText())!.AsObject();
        }

        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        return JsonNode.Parse(text)!.AsObject();
    }

    public static string Describe(JsonObject json) => json.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

    public static void AssertOk(JsonObject json)
    {
        Xunit.Assert.True(json["ok"]!.GetValue<bool>(), Describe(json));
    }

    public static string FirstErrorCode(JsonObject json) => json["errors"]![0]!["code"]!.GetValue<string>();
}
