using System.Reflection;
using System.Text.RegularExpressions;
using ArchitectLuna.Cli.Commands;
using ArchitectLuna.Cli.Output;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using Xunit;

namespace ArchitectLuna.Template.Tests.AiNative;

/// <summary>
/// Sprint 2 stories 2.1 and 2.4 (docs/plans/008-ai-native-cli.md): the usage guide, the root
/// AGENTS.md, the Claude skill and every scaffolded AGENTS.md say the same, true things: every
/// complete spec example in them is valid, and the guide names every option value, error code and
/// exit code the CLI has.
/// </summary>
public sealed partial class AgentGuideTests
{
    private static string Read(params string[] parts) => SchemaAndSamplesTests.Read(parts);

    [Fact]
    public void EveryCompleteSpecExampleInTheGuides_IsValid()
    {
        var sources = new[]
        {
            ("AGENTS.md", Read("AGENTS.md")),
            ("guide", GuideCommand.Text()),
            ("skill reference", Read(".claude", "skills", "architect-luna", "references", "spec-patterns.md")),
        };

        var count = 0;
        foreach (var (name, text) in sources)
        {
            foreach (Match block in YamlBlock().Matches(text.Replace("\r\n", "\n")))
            {
                var yaml = block.Groups[1].Value;
                if (!Regex.IsMatch(yaml, "^solution:", RegexOptions.Multiline))
                {
                    continue; // a fragment, not a whole spec
                }

                SchemaAndSamplesTests.AssertValidSpec(yaml, $"{name} example {count}");
                count++;
            }
        }

        Assert.True(count >= 5, $"expected the guides to hold at least 5 complete spec examples, found {count}");
    }

    [Fact]
    public void Guide_NamesEveryOptionValue_ErrorCode_AndCommand()
    {
        var guide = GuideCommand.Text();
        var vocabulary = SpecApplier.Vocabulary;
        var values = vocabulary.Adapter.Allowed
            .Concat(vocabulary.Persistence.Allowed)
            .Concat(vocabulary.Framework.Allowed)
            .Concat(vocabulary.SolutionFormat.Allowed)
            .Concat(SpecVocabulary.Architecture.Allowed)
            .Concat(SpecVocabulary.ApiStyle.Allowed)
            .Concat(SpecVocabulary.DatabaseApplyMode.Allowed)
            .Concat(SpecVocabulary.CommandKinds);
        foreach (var value in values)
        {
            Assert.Contains($"`{value}`", guide);
        }

        var internalCodes = new[] { CliErrorCodes.Usage, CliErrorCodes.Unexpected, CliErrorCodes.FileExists };
        foreach (var code in Constants(typeof(SpecErrorCodes)).Concat(Constants(typeof(CliErrorCodes))).Except(internalCodes))
        {
            Assert.Contains($"`{code}`", guide);
        }

        foreach (var command in new[] { "validate", "plan", "apply", "spec init", "spec export", "schema", "--json", "--allow-removals", "--dry-run" })
        {
            Assert.Contains(command, guide);
        }

        foreach (var exitCode in new[] { ExitCodes.Ok, ExitCodes.InvalidSpec, ExitCodes.Refused, ExitCodes.Failed, ExitCodes.Usage })
        {
            Assert.Contains($"| {exitCode} |", guide);
        }
    }

    [Fact]
    public void RootAgentGuide_CoversUsingAndChangingTheTool()
    {
        var agents = Read("AGENTS.md");
        Assert.Contains("# Part 1: Using ArchitectLuna", agents);
        Assert.Contains("# Part 2: Changing ArchitectLuna", agents);
        Assert.Contains("architect-luna guide", agents);
        Assert.Contains("--allow-removals", agents);
        Assert.Contains("architect:region", agents);
        Assert.Contains(".claude/skills/architect-luna/", agents);
        Assert.Contains("AGENTS.md", Read("CLAUDE.md"));

        var skill = Read(".claude", "skills", "architect-luna", "SKILL.md").Replace("\r\n", "\n");
        Assert.StartsWith("---\nname: architect-luna\ndescription: ", skill);
        foreach (var step in new[] { "validate <spec> --json", "plan <spec> --json", "apply <spec> --json", "dotnet build", "dotnet test", "--allow-removals" })
        {
            Assert.Contains(step, skill);
        }
    }

    [Fact]
    public void ScaffoldedAgentGuide_SaysWhatIsGeneratedAndHowToChangeIt()
    {
        var agents = AgentFiles.AgentsMd("BillingService", "mediator", "efcore-postgres", SolutionLayout.CleanArchitecture, "BillingService.slnx");

        Assert.StartsWith("# Agent guide: BillingService", agents);
        Assert.Contains("`clean-architecture`, adapter `mediator`, persistence `efcore-postgres`", agents);
        Assert.Contains("src/BillingService.Application/Features/<Feature>/<Operation>/", agents);
        Assert.Contains("architect-luna validate architect.yaml", agents);
        Assert.Contains("architect-luna spec export", agents);
        Assert.Contains("dotnet build BillingService.slnx && dotnet test BillingService.slnx", agents);
        Assert.Contains("--allow-removals", agents);
        Assert.Contains("// <architect:region name=\"...\">", agents);
        Assert.Contains("AGENTS.md", AgentFiles.ClaudeMd);

        var slice = AgentFiles.AgentsMd("Shop", "wolverine", "in-memory", SolutionLayout.VerticalSlice, "Shop.sln");
        Assert.Contains("src/Shop.Api/Features/<Feature>/<Operation>/", slice);
    }

    private static IEnumerable<string> Constants(Type type) =>
        type.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!);

    [GeneratedRegex("```yaml\\n(.*?)```", RegexOptions.Singleline)]
    private static partial Regex YamlBlock();
}
