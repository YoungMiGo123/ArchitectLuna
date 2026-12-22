using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace ArchitectLuna.Mcp;

/// <summary>The guide, the schema and the samples as MCP resources, for clients that read resources.</summary>
[McpServerResourceType]
public sealed class ArchitectLunaResources
{
    [McpServerResource(UriTemplate = "architect-luna://guide", Name = "guide", Title = "ArchitectLuna guide", MimeType = "text/markdown")]
    [Description("Usage guide: spec format, workflow, guardrails, exit codes.")]
    public static string Guide() => ArchitectLunaService.Guide();

    [McpServerResource(UriTemplate = "architect-luna://schema", Name = "schema", Title = "Spec JSON Schema", MimeType = "application/schema+json")]
    [Description("JSON Schema for ArchitectLuna spec files.")]
    public static string Schema() => ArchitectLunaService.Schema();

    [McpServerResource(UriTemplate = "architect-luna://samples/{name}", Name = "sample", Title = "Sample spec", MimeType = "application/yaml")]
    [Description("A sample spec by file name, e.g. architect-luna://samples/billing.yaml (list_samples lists them).")]
    public static string Sample(string name) =>
        ArchitectLunaService.Sample(name) ?? throw new McpException($"There is no sample called '{name}'. Samples: {string.Join(", ", ArchitectLunaService.SampleNames())}.");
}
