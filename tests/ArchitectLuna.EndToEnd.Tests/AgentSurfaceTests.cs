using System.Text.Json.Nodes;
using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Sprint 2, story 2.3 (docs/plans/008-ai-native-cli.md): the real CLI as an agent drives it.
/// `--json` puts exactly one JSON document on stdout, exit codes follow the contract
/// (0 ok, 1 invalid spec, 2 refused, 64 bad command line), `plan` writes nothing, and a new
/// solution carries its own AGENTS.md/CLAUDE.md.
/// </summary>
public sealed class AgentSurfaceTests
{
    private static JsonNode Json(ProcessResult result)
    {
        try
        {
            return JsonNode.Parse(result.StandardOutput) ?? throw new InvalidOperationException("null JSON");
        }
        catch (Exception ex)
        {
            throw new Xunit.Sdk.XunitException($"stdout is not one JSON document ({ex.Message}):\n{result}");
        }
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void ValidatePlanApply_WithJson_FollowTheExitCodeContract_AndPlanWritesNothing()
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            // Bad command lines exit 64.
            Assert.Equal(64, ProcessRunner.RunCli(cli, workDir, "no-such-command").ExitCode);
            Assert.Equal(64, ProcessRunner.RunCli(cli, workDir, "apply").ExitCode);

            // A missing spec is an invalid spec (1), reported as JSON.
            var missing = ProcessRunner.RunCli(cli, workDir, "validate", "nope.yaml", "--json");
            Assert.Equal(1, missing.ExitCode);
            Assert.Equal("spec-not-found", Json(missing)["errors"]![0]!["code"]!.GetValue<string>());

            // Typos: exit 1, with line, column, code and a suggestion.
            File.WriteAllText(Path.Combine(workDir, "typo.yaml"), "solution: Shop\npersistence: none\nfeatures:\n  - name: Orders\n    entities:\n      - name: Order\n        feilds: [Total: decimal]\n");
            var typo = ProcessRunner.RunCli(cli, workDir, "validate", "typo.yaml", "--json");
            Assert.Equal(1, typo.ExitCode);
            var error = Json(typo)["errors"]![0]!;
            Assert.Equal(("unknown-key", 7, 9, "fields"), (error["code"]!.GetValue<string>(), error["line"]!.GetValue<int>(), error["column"]!.GetValue<int>(), error["suggestion"]!.GetValue<string>()));

            // A valid spec: validate and plan exit 0; plan lists the endpoints and writes nothing.
            File.WriteAllText(Path.Combine(workDir, "shop.yaml"), "solution: Shop\npersistence: none\nfeatures:\n  - name: Orders\n    entities:\n      - name: Order\n        fields: [Total: decimal]\n");
            var valid = ProcessRunner.RunCli(cli, workDir, "validate", "shop.yaml", "--json");
            Assert.True(valid.ExitCode == 0, valid.ToString());
            Assert.Equal(5, Json(valid)["summary"]!["endpoints"]!.GetValue<int>());

            var plan = ProcessRunner.RunCli(cli, workDir, "plan", "shop.yaml", "--json");
            Assert.True(plan.ExitCode == 0, plan.ToString());
            var planJson = Json(plan);
            Assert.Equal("create", planJson["action"]!.GetValue<string>());
            Assert.True(planJson["wouldApply"]!.GetValue<bool>());
            Assert.Contains(planJson["endpoints"]!.AsArray(), e => e!["method"]!.GetValue<string>() == "POST" && e["route"]!.GetValue<string>() == "/api/v1/orders");
            Assert.NotEmpty(planJson["files"]!["create"]!.AsArray());
            Assert.False(Directory.Exists(Path.Combine(workDir, "Shop")), "plan must not write anything");

            // apply --json: stdout is only the JSON result; the solution has its agent guide.
            var apply = ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--json", "--no-format");
            Assert.True(apply.ExitCode == 0, apply.ToString());
            var applyJson = Json(apply);
            var root = applyJson["root"]!.GetValue<string>();
            Assert.True(applyJson["files"]!["generated"]!.GetValue<int>() > 0);
            Assert.Equal($"dotnet build \"{root}\"", applyJson["next"]![0]!.GetValue<string>());
            Assert.Contains("# Agent guide: Shop", File.ReadAllText(Path.Combine(root, "AGENTS.md")));
            Assert.Contains("AGENTS.md", File.ReadAllText(Path.Combine(root, "CLAUDE.md")));

            // Removing the feature: plan and apply both refuse with 2 until --allow-removals.
            File.WriteAllText(Path.Combine(workDir, "shop.yaml"), "solution: Shop\npersistence: none\n");
            var refusedPlan = ProcessRunner.RunCli(cli, workDir, "plan", "shop.yaml", "--json");
            Assert.Equal(2, refusedPlan.ExitCode);
            var refusedJson = Json(refusedPlan);
            Assert.Equal("removal-needs-flag", refusedJson["errors"]![0]!["code"]!.GetValue<string>());
            Assert.NotEmpty(refusedJson["files"]!["delete"]!.AsArray());
            Assert.Equal(2, ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--no-format").ExitCode);
            Assert.True(Directory.Exists(Path.Combine(root, "src", "Shop.Api", "Features", "Orders")) || Directory.Exists(Path.Combine(root, "src", "Shop.Application", "Features", "Orders")), "a refused apply must not delete anything");

            // Changing a fixed setting is refused with 2 too.
            File.WriteAllText(Path.Combine(workDir, "shop.yaml"), "solution: Shop\npersistence: none\nadapter: wolverine\n");
            var fixedSetting = ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--json", "--no-format");
            Assert.Equal(2, fixedSetting.ExitCode);
            Assert.Equal("fixed-setting-changed", Json(fixedSetting)["errors"]![0]!["code"]!.GetValue<string>());

            // The removal goes through with the flag, and dry-run is plan.
            File.WriteAllText(Path.Combine(workDir, "shop.yaml"), "solution: Shop\npersistence: none\n");
            Assert.Equal(0, ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--dry-run", "--allow-removals").ExitCode);
            var removed = ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--json", "--no-format", "--allow-removals");
            Assert.True(removed.ExitCode == 0, removed.ToString());
            Assert.NotEmpty(Json(removed)["files"]!["removed"]!.AsArray());
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void SpecInit_SchemaAndGuide_WorkWithoutASolution()
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var init = ProcessRunner.RunCli(cli, workDir, "spec", "init", "starter.yaml", "--solution", "Starter", "--persistence", "efcore-postgres");
            Assert.True(init.ExitCode == 0, init.ToString());
            Assert.StartsWith("# yaml-language-server: $schema=./architect-luna.spec.schema.json", File.ReadAllText(Path.Combine(workDir, "starter.yaml")));
            Assert.True(File.Exists(Path.Combine(workDir, "architect-luna.spec.schema.json")));
            Assert.True(File.Exists(Path.Combine(workDir, "features", "orders.yaml")));
            Assert.Equal(0, ProcessRunner.RunCli(cli, workDir, "validate", "starter.yaml").ExitCode);
            Assert.Equal(0, ProcessRunner.RunCli(cli, workDir, "validate", "features/orders.yaml").ExitCode);
            Assert.Equal(2, ProcessRunner.RunCli(cli, workDir, "spec", "init", "starter.yaml").ExitCode); // exists, no --force

            var schema = ProcessRunner.RunCli(cli, workDir, "schema");
            Assert.Equal(0, schema.ExitCode);
            Assert.Equal("ArchitectLuna solution spec", JsonNode.Parse(schema.StandardOutput)!["title"]!.GetValue<string>());

            var guide = ProcessRunner.RunCli(cli, workDir, "guide");
            Assert.Equal(0, guide.ExitCode);
            Assert.StartsWith("# ArchitectLuna usage guide", guide.StandardOutput);
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }
}
