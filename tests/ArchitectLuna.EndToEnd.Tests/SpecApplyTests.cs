using System.Security.Cryptography;
using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Sprint 1, Epic 1 (docs/plans/007-spec-file-apply.md): one spec file in, a whole solution out.
/// Applies the billing and catalog samples (<c>samples/{name}/</c>) through the real CLI and builds the results,
/// then re-applies changed specs to prove hand-edited code survives, removals are guarded and
/// backed up, and an exported spec round-trips.
/// </summary>
public sealed class SpecApplyTests
{
    /// <summary>Copies <c>samples/{name}/</c> (solution.yaml + modules/) into the work folder, as a user would start.</summary>
    private static string CopySample(string name, string workDir)
    {
        var source = Path.Combine(CliLocator.LocateRepoRoot(AppContext.BaseDirectory), "samples", name);
        var target = Path.Combine(workDir, name);
        foreach (var file in Directory.GetFiles(source, "*.yaml", SearchOption.AllDirectories))
        {
            var to = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(file, to);
        }

        return target;
    }

    private static void AssertOk(ProcessResult result, string what) =>
        Assert.True(result.ExitCode == 0, $"{what} failed:\n{result}");

    private static void AssertBuilds(string solutionRoot, string when)
    {
        var build = ProcessRunner.RunDotnetBuild(solutionRoot);
        Assert.True(build.ExitCode == 0, $"build failed {when}:\n{build}");
    }

    private static Dictionary<string, string> HashSources(string root) =>
        Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToDictionary(p => Path.GetRelativePath(root, p), p => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))));

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void BillingSample_AppliesBuilds_ThenReappliesChangedSpecKeepingHandEdits()
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var specDir = CopySample("billing", workDir);

            AssertOk(ProcessRunner.RunCli(cli, specDir, "apply", "solution.yaml", "--no-format"), "first apply");
            var root = Path.Combine(specDir, "BillingService");
            Assert.True(File.Exists(Path.Combine(root, "BillingService.slnx")));
            AssertHasAspireProjectsAndReadme(root, "BillingService");
            var invoicesApp = Path.Combine(root, "src", "BillingService.Application", "Modules", "Billing", "Features", "Invoices");
            var customersApp = Path.Combine(root, "src", "BillingService.Application", "Modules", "Customers", "Features", "Customers");
            Assert.True(File.Exists(Path.Combine(invoicesApp, "CreateLineItem", "CreateLineItemHandler.cs")));
            Assert.True(File.Exists(Path.Combine(invoicesApp, "VoidInvoice", "VoidInvoiceHandler.cs")));
            AssertBuilds(root, "after the first apply");

            // Unchanged spec: nothing generated changes.
            var before = HashSources(root);
            var unchanged = ProcessRunner.RunCli(cli, specDir, "apply", "solution.yaml", "--no-format");
            AssertOk(unchanged, "unchanged re-apply");
            Assert.Contains("already matches", unchanged.CombinedOutputNormalized());
            Assert.Equal(before, HashSources(root));

            // Hand-edit a handler, then grow two feature files: a new field and a new entity.
            var customerHandler = Path.Combine(customersApp, "CreateCustomer", "CreateCustomerHandler.cs");
            File.WriteAllText(customerHandler, File.ReadAllText(customerHandler).Replace(
                "// <architect:region name=\"handler-body\">",
                "// <architect:region name=\"handler-body\">\n        // HAND-WRITTEN: keep me"));

            var customersSpec = Path.Combine(specDir, "modules", "customers", "customers.yaml");
            File.WriteAllText(customersSpec, File.ReadAllText(customersSpec).Replace("rules: [EmailAddress()]", "rules: [EmailAddress()]\n      - Phone: string"));
            var invoicesSpec = Path.Combine(specDir, "modules", "billing", "invoices.yaml");
            File.WriteAllText(invoicesSpec, File.ReadAllText(invoicesSpec).Replace("\ncommands:", "\n  - name: Payment\n    fields:\n      - InvoiceId: Guid\n      - AmountCents: long\ncommands:"));

            var reapply = ProcessRunner.RunCli(cli, specDir, "apply", "solution.yaml", "--no-format");
            AssertOk(reapply, "re-apply with additions");
            var output = reapply.CombinedOutputNormalized();
            Assert.Contains("added: field Customers.Customer.Phone", output);
            Assert.Contains("added: entity Invoices.Payment", output);
            Assert.Contains("CreateCustomerHandler.cs (region 'handler-body')", output);

            Assert.Contains("HAND-WRITTEN: keep me", File.ReadAllText(customerHandler));
            Assert.Contains("Phone", File.ReadAllText(Path.Combine(customersApp, "CreateCustomer", "CreateCustomerCommand.cs")));
            Assert.True(File.Exists(Path.Combine(invoicesApp, "CreatePayment", "CreatePaymentHandler.cs")));
            AssertBuilds(root, "after re-applying the grown spec");

            // Export a spec from the solution and apply it back: no model changes.
            AssertOk(ProcessRunner.RunCli(cli, root, "spec", "export"), "spec export");
            var roundTrip = ProcessRunner.RunCli(cli, root, "apply", "architect.yaml", "--no-format");
            AssertOk(roundTrip, "apply of the exported spec");
            Assert.Contains("already matches", roundTrip.CombinedOutputNormalized());
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void CatalogSample_AppliesBuilds_ThenRemovalIsGuardedAndBackedUp()
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var specDir = CopySample("catalog", workDir);

            AssertOk(ProcessRunner.RunCli(cli, specDir, "apply", "solution.yaml", "--no-format"), "first apply");
            var root = Path.Combine(specDir, "CatalogService");
            Assert.True(File.Exists(Path.Combine(root, "CatalogService.slnx")));
            AssertHasAspireProjectsAndReadme(root, "CatalogService");
            AssertBuilds(root, "after the first apply");

            var features = Path.Combine(root, "src", "CatalogService.Api", "Modules", "Catalog", "Features");
            var categoryHandler = Path.Combine(features, "Categories", "CreateCategory", "CreateCategoryHandler.cs");
            File.WriteAllText(categoryHandler, File.ReadAllText(categoryHandler).Replace(
                "// <architect:region name=\"handler-body\">",
                "// <architect:region name=\"handler-body\">\n        // HAND-WRITTEN category code"));

            // Removing a feature is deleting its file.
            File.Delete(Path.Combine(specDir, "modules", "catalog", "categories.yaml"));

            var refused = ProcessRunner.RunCli(cli, specDir, "apply", "solution.yaml", "--no-format");
            Assert.NotEqual(0, refused.ExitCode);
            Assert.Contains("--allow-removals", refused.CombinedOutputNormalized());
            Assert.Contains("feature Catalog/Categories", refused.CombinedOutputNormalized());
            Assert.True(File.Exists(categoryHandler), "a refused apply must not delete anything");

            var allowed = ProcessRunner.RunCli(cli, specDir, "apply", "solution.yaml", "--no-format", "--allow-removals");
            AssertOk(allowed, "apply with --allow-removals");
            Assert.False(Directory.Exists(Path.Combine(features, "Categories")));
            var backup = Path.Combine(root, ".architect", "removed", "src", "CatalogService.Api", "Modules", "Catalog", "Features", "Categories", "CreateCategory", "CreateCategoryHandler.cs");
            Assert.Contains("HAND-WRITTEN category code", File.ReadAllText(backup));
            Assert.DoesNotContain("Categories/", File.ReadAllText(Path.Combine(root, ".architect", "manifest.json")));
            Assert.False(File.Exists(Path.Combine(root, ".architect", "features", "Catalog", "Categories.yaml")));
            AssertBuilds(root, "after removing a feature");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    [Fact]
    [Trait("Category", "EndToEnd")]
    public void InvalidSpec_ConflictingSettings_AndRetiredAdapter_AreRefusedWithoutWriting()
    {
        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            File.WriteAllText(Path.Combine(workDir, "bad.yaml"), "solution: Broken\nfeatures:\n  - name: Orders\n    entities:\n      - name: Order\n        feilds: [Total: decimal]\n");
            var invalid = ProcessRunner.RunCli(cli, workDir, "apply", "bad.yaml", "--no-format");
            Assert.NotEqual(0, invalid.ExitCode);
            Assert.Contains("unknown key 'feilds'", invalid.CombinedOutputNormalized());
            Assert.False(Directory.Exists(Path.Combine(workDir, "Broken")));

            File.WriteAllText(Path.Combine(workDir, "old.yaml"), "solution: Old\nadapter: mediatr\n");
            var retired = ProcessRunner.RunCli(cli, workDir, "apply", "old.yaml", "--no-format");
            Assert.NotEqual(0, retired.ExitCode);
            Assert.Contains("replaced by 'mediator'", retired.CombinedOutputNormalized());

            var retiredNewApi = ProcessRunner.RunCli(cli, workDir, "new", "api", "Old", "--adapter", "mediatr", "--no-format");
            Assert.NotEqual(0, retiredNewApi.ExitCode);
            Assert.Contains("replaced by 'mediator'", retiredNewApi.CombinedOutputNormalized());
            Assert.False(Directory.Exists(Path.Combine(workDir, "Old")));

            File.WriteAllText(Path.Combine(workDir, "tiny.yaml"), "solution: Tiny\npersistence: none\n");
            AssertOk(ProcessRunner.RunCli(cli, workDir, "apply", "tiny.yaml", "--no-format"), "apply of a minimal spec");
            File.WriteAllText(Path.Combine(workDir, "tiny.yaml"), "solution: Tiny\npersistence: none\nadapter: wolverine\narchitecture: vertical-slice\n");
            var conflict = ProcessRunner.RunCli(cli, workDir, "apply", "tiny.yaml", "--no-format");
            Assert.NotEqual(0, conflict.ExitCode);
            var conflictOutput = conflict.CombinedOutputNormalized();
            Assert.Contains("adapter: the solution has 'mediator', the spec says 'wolverine'", conflictOutput);
            Assert.Contains("architecture: the solution has 'clean-architecture', the spec says 'vertical-slice'", conflictOutput);
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    /// <summary>docs/plans/011: every solution gets an AppHost and ServiceDefaults registered in its solution file, and a README.</summary>
    private static void AssertHasAspireProjectsAndReadme(string root, string solution)
    {
        Assert.True(File.Exists(Path.Combine(root, "src", $"{solution}.AppHost", $"{solution}.AppHost.csproj")));
        Assert.True(File.Exists(Path.Combine(root, "src", $"{solution}.AppHost", "AppHost.cs")));
        Assert.True(File.Exists(Path.Combine(root, "src", $"{solution}.ServiceDefaults", $"{solution}.ServiceDefaults.csproj")));
        var solutionFile = Directory.GetFiles(root, $"{solution}.sln*").Single();
        var solutionText = File.ReadAllText(solutionFile);
        Assert.Contains($"{solution}.AppHost.csproj", solutionText);
        Assert.Contains($"{solution}.ServiceDefaults.csproj", solutionText);
        Assert.Contains("builder.AddServiceDefaults();", File.ReadAllText(Path.Combine(root, "src", $"{solution}.Api", "Program.cs")));
        var readme = File.ReadAllText(Path.Combine(root, "README.md"));
        Assert.Contains($"dotnet run --project src/{solution}.AppHost", readme);
        Assert.Contains("## Projects", readme);
    }
}
