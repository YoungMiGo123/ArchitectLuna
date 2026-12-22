using System.Text.Json.Nodes;
using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// The MCP server (docs/mcp.md) driven the way an AI agent drives it: the real
/// architect-luna-mcp process over stdio with the official MCP client, init → write → validate →
/// plan → apply → build, then export the spec back and plan again (no changes).
/// </summary>
public sealed class McpServerEndToEndTests
{
    private const string EnvVarOverride = "ARCHITECTLUNA_MCP_PATH";

    private static string ResolveServerDll()
    {
        var overridePath = Environment.GetEnvironmentVariable(EnvVarOverride);
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return overridePath;
        }

        var project = Path.Combine(CliLocator.LocateRepoRoot(AppContext.BaseDirectory), "src", "ArchitectLuna.Mcp");
        foreach (var configuration in new[] { "Debug", "Release" })
        {
            var candidate = Path.Combine(project, "bin", configuration, "net10.0", "architect-luna-mcp.dll");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException($"Build src/ArchitectLuna.Mcp first (or set {EnvVarOverride}).");
    }

    private static async Task<JsonObject> Call(McpClient client, string tool, Dictionary<string, object?> arguments)
    {
        var result = await client.CallToolAsync(tool, arguments);
        var json = JsonNode.Parse(result.Content.OfType<TextContentBlock>().Single().Text)!.AsObject();
        Assert.True(json["ok"]!.GetValue<bool>() && result.IsError != true, $"{tool} failed:\n{json}");
        return json;
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public async Task AnAgentOverStdio_GeneratesASolutionThatBuilds()
    {
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            await using var client = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions
            {
                Name = "architect-luna",
                Command = "dotnet",
                Arguments = [ResolveServerDll(), "--root", workDir],
                WorkingDirectory = workDir,
            }));

            await Call(client, "init_spec", new() { ["path"] = "shop.yaml", ["solution"] = "McpShop" });

            // The agent writes one file per feature, as the guide says.
            await Call(client, "write_spec", new()
            {
                ["path"] = "features/products.yaml",
                ["text"] = """
                    name: Products
                    entities:
                      - name: Product
                        fields:
                          - name: Name
                            type: string
                            rules: [NotEmpty(), MaximumLength(200)]
                          - PriceCents: long
                          - Description: string?
                    """,
            });
            await Call(client, "write_spec", new()
            {
                ["path"] = "features/orders.yaml",
                ["text"] = """
                    name: Orders
                    entities:
                      - name: Order
                        fields:
                          - ProductId: Guid
                          - Quantity: int
                    commands:
                      - name: CancelOrder
                        kind: update
                        fields:
                          - Reason: string
                    """,
            });

            var validate = await Call(client, "validate_spec", new() { ["specPath"] = "shop.yaml" });
            Assert.Contains(validate["endpoints"]!.AsArray(), e => e!["route"]!.GetValue<string>() == "/api/v1/products");

            var plan = await Call(client, "plan", new() { ["specPath"] = "shop.yaml", ["outputDirectory"] = "out" });
            Assert.Equal("create", plan["action"]!.GetValue<string>());
            Assert.False(Directory.Exists(Path.Combine(workDir, "out")));

            var apply = await Call(client, "apply", new() { ["specPath"] = "shop.yaml", ["outputDirectory"] = "out", ["format"] = false });
            var root = apply["root"]!.GetValue<string>();
            Assert.Equal(Path.Combine(workDir, "out", "McpShop"), root);
            Assert.True(File.Exists(Path.Combine(root, "McpShop.slnx")));
            Assert.True(File.Exists(Path.Combine(root, "src", "McpShop.Application", "Features", "Orders", "CancelOrder", "CancelOrderHandler.cs")));

            var build = await Call(client, "build_solution", new() { ["solutionDirectory"] = root });
            Assert.True(build["steps"]![0]!["ok"]!.GetValue<bool>(), build.ToJsonString());

            // Round trip: the spec exported from the solution plans to no changes.
            await Call(client, "export_spec", new() { ["solutionDirectory"] = root });
            var replan = await Call(client, "plan", new() { ["specPath"] = Path.Combine(root, "architect.yaml") });
            Assert.Equal("update", replan["action"]!.GetValue<string>());
            Assert.Empty(replan["changes"]!["added"]!.AsArray());
            Assert.Empty(replan["changes"]!["removed"]!.AsArray());
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }
}
