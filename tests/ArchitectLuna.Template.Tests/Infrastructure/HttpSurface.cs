using System.Text.RegularExpressions;
using ArchitectLuna.Core.Generation;

namespace ArchitectLuna.Template.Tests.Infrastructure;

/// <summary>
/// Reads the HTTP surface ("VERB /route") out of generated code, for either API style, so tests
/// can compare the two styles' URLs directly.
/// </summary>
public static class HttpSurface
{
    /// <summary>Every <c>app.MapX("/route")</c> in the generated Minimal API endpoint files.</summary>
    public static IReadOnlyList<string> MinimalApi(IReadOnlyList<GeneratedFile> files) =>
        files
            .Where(f => f.RelativePath.EndsWith("Endpoint.cs", StringComparison.Ordinal))
            .SelectMany(f => Regex.Matches(f.Content, @"app\.Map(?<verb>Get|Post|Put|Delete)\(""(?<route>[^""]+)""").Cast<Match>())
            .Select(m => $"{m.Groups["verb"].Value.ToUpperInvariant()} {m.Groups["route"].Value}")
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// Every action of every generated controller as an absolute route: the controller's
    /// <c>[Route(".../[controller]")]</c> resolved the way the generated KebabCaseRouteTransformer
    /// does it, joined with the action's relative template (an absolute template wins).
    /// </summary>
    public static IReadOnlyList<string> Controllers(IReadOnlyList<GeneratedFile> files) =>
        files
            .Where(f => f.RelativePath.EndsWith("Controller.cs", StringComparison.Ordinal))
            .SelectMany(f =>
            {
                var template = Regex.Match(f.Content, @"\[Route\(""(?<t>[^""]*\[controller\])""\)\]").Groups["t"].Value;
                Assert(template.Length > 0, $"{f.RelativePath} has no [Route(\".../[controller]\")]");
                var name = Regex.Match(f.Content, @"class (?<name>\w+)Controller\b").Groups["name"].Value;
                var prefix = "/" + template.Replace("[controller]", Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", "-").ToLowerInvariant());
                return Regex.Matches(f.Content, @"\[Http(?<verb>Get|Post|Put|Delete)(\(""(?<template>[^""]*)""\))?\]").Cast<Match>()
                    .Select(m =>
                    {
                        var action = m.Groups["template"].Value;
                        var route = action.StartsWith('/') ? action : action.Length == 0 ? prefix : $"{prefix}/{action}";
                        return $"{m.Groups["verb"].Value.ToUpperInvariant()} {route}";
                    });
            })
            .OrderBy(s => s, StringComparer.Ordinal)
            .ToList();

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new Xunit.Sdk.XunitException(message);
        }
    }
}
