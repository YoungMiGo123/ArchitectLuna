using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;
using static ArchitectLuna.Mcp.Tests.McpTestSupport;

namespace ArchitectLuna.Mcp.Tests;

/// <summary>
/// Drives the real server process over stdio with the official MCP client: the handshake, the tool
/// and resource lists, and the spec workflow up to plan (the full apply + build run is in the
/// EndToEnd suite). Proves stdout carries only the protocol.
/// </summary>
public sealed class StdioProtocolTests
{
    private static readonly string[] ExpectedTools =
    [
        "get_guide", "get_schema", "list_samples", "get_sample", "init_spec", "write_spec",
        "validate_spec", "plan", "apply", "export_spec", "list_packs", "update_packs", "build_solution",
    ];

    [Fact]
    public async Task Handshake_ListsEveryToolAndResource()
    {
        using var temp = new TempFolder();
        await using var client = await StartServerAsync(temp.Path);

        Assert.Equal("architect-luna", client.ServerInfo!.Name);
        Assert.Contains("validate_spec", client.ServerInstructions);

        var tools = await client.ListToolsAsync();
        Assert.Equal(ExpectedTools.Order(), tools.Select(t => t.Name).Order());
        Assert.All(tools, t => Assert.False(string.IsNullOrWhiteSpace(t.Description)));

        var resources = await client.ListResourcesAsync();
        Assert.Contains(resources, r => r.Uri == "architect-luna://guide");
        Assert.Contains(resources, r => r.Uri == "architect-luna://schema");
        var templates = await client.ListResourceTemplatesAsync();
        Assert.Contains(templates, t => t.UriTemplate == "architect-luna://samples/{name}");

        var guide = await client.ReadResourceAsync("architect-luna://guide");
        Assert.Contains("allow-removals", Assert.IsType<TextResourceContents>(guide.Contents.Single()).Text);
        var sample = await client.ReadResourceAsync("architect-luna://samples/billing.yaml");
        Assert.Contains("solution: BillingService", Assert.IsType<TextResourceContents>(sample.Contents.Single()).Text);
    }

    [Fact]
    public async Task InitValidatePlan_OverStdio_ReturnStructuredResults()
    {
        using var temp = new TempFolder();
        await using var client = await StartServerAsync(temp.Path);

        var init = await client.CallAsync("init_spec", new() { ["path"] = "shop.yaml", ["solution"] = "Shop" });
        AssertOk(init);
        var example = init["exampleFeature"]!;
        AssertOk(await client.CallAsync("write_spec", new() { ["path"] = example["path"]!.GetValue<string>(), ["text"] = example["text"]!.GetValue<string>() }));

        var validate = await client.CallAsync("validate_spec", new() { ["specPath"] = "shop.yaml" });
        AssertOk(validate);
        Assert.Contains(validate["endpoints"]!.AsArray(), e => e!["route"]!.GetValue<string>() == "/api/v1/orders");

        var plan = await client.CallAsync("plan", new() { ["specPath"] = "shop.yaml" });
        AssertOk(plan);
        Assert.Equal("create", plan["action"]!.GetValue<string>());
        Assert.False(Directory.Exists(temp.Combine("Shop")));

        var invalid = await client.CallToolAsync("validate_spec", new Dictionary<string, object?> { ["specText"] = "solution: 1Bad\n" });
        Assert.True(invalid.IsError);
        Assert.Equal(1, Json(invalid)["exitCode"]!.GetValue<int>());

        var escape = await client.CallAsync("write_spec", new() { ["path"] = "../escape.yaml", ["text"] = "solution: X\n" });
        Assert.Equal(ArchitectLunaService.OutsideWorkspaceCode, FirstErrorCode(escape));
    }
}
