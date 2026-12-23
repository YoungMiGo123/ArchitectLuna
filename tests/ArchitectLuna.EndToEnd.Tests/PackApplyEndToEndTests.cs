using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Plan 020 (packs foundation): the example pack in <c>packs/examples/house-rules</c> applied from a
/// local folder, both adapters, through the real CLI; the solution builds, editing the pack and
/// applying again changes the files it shapes, and <c>--locked</c> refuses the edit until
/// <c>packs update</c>.
/// </summary>
public sealed class PackApplyEndToEndTests
{
    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("mediator", "in-memory", "clean-architecture")]
    [InlineData("wolverine", "efcore-postgres", "vertical-slice")]
    public void ExamplePack_FromAFolder_Builds_AndAnEditShowsUpOnTheNextApply(string adapter, string persistence, string architecture)
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var pack = Path.Combine(workDir, "house-rules");
            CopyFolder(Path.Combine(CliLocator.LocateRepoRoot(AppContext.BaseDirectory), "packs", "examples", "house-rules"), pack);
            File.WriteAllText(Path.Combine(workDir, "shop.yaml"), $"""
                solution: PackShop
                adapter: {adapter}
                persistence: {persistence}
                architecture: {architecture}
                packs:
                  - source: ./house-rules
                features:
                  - name: Products
                    entities:
                      - name: Product
                        fields:
                          - Name: string
                          - name: PriceCents
                            type: long
                            rules: [GreaterThan(0)]
                """);

            var first = ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--no-format");
            Assert.True(first.ExitCode == 0, first.ToString());
            Assert.Contains("examples/house-rules is new", first.CombinedOutputNormalized());
            var root = Path.Combine(workDir, "PackShop");
            Assert.True(File.Exists(Path.Combine(root, ".architect", "packs.lock")));
            Assert.True(File.Exists(Path.Combine(root, "docs", "house-rules.md")));
            var handler = Directory.GetFiles(root, "CreateProductHandler.cs", SearchOption.AllDirectories).Single();
            Assert.Contains("Tracing.StartActivity(\"CreateProductHandler\")", File.ReadAllText(handler));

            var build = ProcessRunner.RunDotnetBuild(root);
            Assert.True(build.ExitCode == 0, build.ToString());

            // Prototype loop: edit the pack, apply again; --locked stops until the change is accepted.
            File.WriteAllText(Path.Combine(pack, "templates", "handler-before-body.sbn"), "        using var span = Tracing.StartActivity(\"house:{{ handler_name }}\");\n");
            var locked = ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--no-format", "--locked");
            Assert.Equal(2, locked.ExitCode);
            Assert.DoesNotContain("house:", File.ReadAllText(handler));

            var second = ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--no-format");
            Assert.True(second.ExitCode == 0, second.ToString());
            Assert.Contains("examples/house-rules changed", second.CombinedOutputNormalized());
            Assert.Contains("CreateProductHandler.cs", second.CombinedOutputNormalized());
            Assert.Contains("Tracing.StartActivity(\"house:CreateProductHandler\")", File.ReadAllText(handler));
            Assert.Equal(0, ProcessRunner.RunCli(cli, workDir, "apply", "shop.yaml", "--no-format", "--locked").ExitCode);
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    private static void CopyFolder(string source, string target)
    {
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var to = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(file, to);
        }
    }
}
