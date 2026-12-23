using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Manifest;
using ArchitectLuna.Core.ProtectedRegions;
using Xunit;

namespace ArchitectLuna.Core.Tests.Manifest;

/// <summary>docs/plans/017, gap 13 (story 9.10): a renamed entity's hand-written code moves to its renamed files.</summary>
public sealed class RenamedFilesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "renamed-" + Guid.NewGuid().ToString("N"));

    private const string OldHandler = "src/App/Features/Customers/CreateCustomer/CreateCustomerHandler.cs";
    private const string NewHandler = "src/App/Features/Customers/CreateClient/CreateClientHandler.cs";
    private const string OldEntity = "src/App/Entities/Customer.cs";
    private const string NewEntity = "src/App/Entities/Client.cs";

    private static string Handler(string entity, string body) => $$"""
        public class Create{{entity}}Handler
        {
            // <architect:region name="services">
            // </architect:region>
            // <architect:region name="handler-body">{{body}}// </architect:region>
        }
        """;

    public RenamedFilesTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Theory]
    [InlineData("CreateCustomerHandler", "CreateClientHandler")]
    [InlineData("GetAllCustomers", "GetAllClients")]
    [InlineData("db.Customers.Add(new Customer())", "db.Clients.Add(new Client())")]
    [InlineData("CustomerResult.From(entity)", "ClientResult.From(entity)")]
    [InlineData("Features/Customers/GetCustomerById/GetCustomerByIdQuery.cs", "Features/Clients/GetClientById/GetClientByIdQuery.cs")]
    [InlineData("Customary customer VIPCustomer", "Customary customer VIPCustomer")]
    public void RenameTokens_ChangesTheNameAsAWordOfPascalCase(string text, string expected) =>
        Assert.Equal(expected, RenamedFiles.RenameTokens(text, "Customer", "Client"));

    [Fact]
    public void RenameTokens_LeavesAnotherEntityThatContainsTheName() =>
        Assert.Equal(
            "new Chauffeur(); db.Chauffeurs; new DriverLicence(); db.DriverLicences; CreateDriverLicenceCommand; GetAllDriverLicences",
            RenamedFiles.RenameTokens(
                "new Driver(); db.Drivers; new DriverLicence(); db.DriverLicences; CreateDriverLicenceCommand; GetAllDriverLicences",
                "Driver", "Chauffeur", new[] { "Chauffeur", "DriverLicence" }));

    [Fact]
    public void RenameTokens_PluralOfANameEndingInY() =>
        Assert.Equal("GetAllParties PartyResult", RenamedFiles.RenameTokens("GetAllCategories CategoryResult", "Category", "Party"));

    [Fact]
    public void Pairs_MatchOldAndNewFiles_WhateverTheFeatureFolderIsCalled()
    {
        var manifest = new GenerationManifest { GeneratedFiles = { OldHandler, OldEntity, "src/App/Other.cs" } };
        var produced = new HashSet<string> { NewHandler, NewEntity, "src/App/Other.cs" };

        var pairs = RenamedFiles.Pairs(manifest, produced, new[] { ("Customer", "Client") });

        Assert.Equal(new[] { (OldEntity, NewEntity), (OldHandler, NewHandler) }, pairs.OrderBy(p => p.From).ToArray());
    }

    [Fact]
    public void Move_CarriesEditedRegions_RenamesTheEntityInThem_AndKeepsACopy()
    {
        var manifest = new GenerationManifest();
        FileWriter.Write(_root, new GeneratedFile(OldHandler, Handler("Customer", "\n        return new Customer();\n        ")), manifest);
        FileWriter.Write(_root, new GeneratedFile(OldEntity, "public class Customer { }"), manifest);
        HandEdits.RecordFiles(_root, new[] { OldHandler, OldEntity }, manifest);
        File.WriteAllText(Path.Combine(_root, OldHandler), Handler("Customer", "\n        // mine\n        return new Customer { Vip = true };\n        "));

        var moved = RenamedFiles.Move(_root, manifest, new HashSet<string> { NewHandler, NewEntity }, new[] { ("Customer", "Client") });

        var move = Assert.Single(moved);
        Assert.Equal((OldHandler, NewHandler), (move.From, move.To));
        Assert.True(File.Exists(Path.Combine(_root, move.BackupPath)));
        Assert.False(File.Exists(Path.Combine(_root, OldHandler)));
        Assert.Contains("return new Client { Vip = true };", File.ReadAllText(Path.Combine(_root, NewHandler)));
        Assert.DoesNotContain(OldHandler, manifest.GeneratedFiles);
        Assert.Contains(NewHandler, manifest.GeneratedFiles);
        Assert.DoesNotContain(manifest.RegionHashes.Keys, k => k.StartsWith(OldHandler, StringComparison.Ordinal));

        // The unedited entity file is left for the run to prune.
        Assert.True(File.Exists(Path.Combine(_root, OldEntity)));

        // Rendered over: the edited region is kept (and reported as stale), the untouched one is refreshed.
        var stale = FileWriter.Write(_root, new GeneratedFile(NewHandler, Handler("Client", "\n        return new Client();\n        ").Replace("// <architect:region name=\"services\">\n", "// <architect:region name=\"services\">\n    // new\n")), manifest);
        var written = File.ReadAllText(Path.Combine(_root, NewHandler));
        Assert.Contains("// mine", written);
        Assert.Contains("// new", written);
        Assert.Equal(new[] { "handler-body" }, stale);
    }

    [Fact]
    public void Move_NeverWritesOverAFileThatIsThere()
    {
        var manifest = new GenerationManifest();
        FileWriter.Write(_root, new GeneratedFile(OldHandler, Handler("Customer", "\n")), manifest);
        File.WriteAllText(Path.Combine(_root, OldHandler), Handler("Customer", "\n// mine\n"));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(_root, NewHandler))!);
        File.WriteAllText(Path.Combine(_root, NewHandler), "mine too");

        Assert.Empty(RenamedFiles.Move(_root, manifest, new HashSet<string> { NewHandler }, new[] { ("Customer", "Client") }));
        Assert.Equal("mine too", File.ReadAllText(Path.Combine(_root, NewHandler)));
    }

    [Fact]
    public void TransformRegions_KeepsEditedHashes_AndRefreshesUntouchedOnes()
    {
        var generated = Handler("Customer", "\n        return new Customer();\n        ");
        var known = ProtectedRegionMerger.MergeTracked(generated, null, new Dictionary<string, string>()).RegionHashes;
        var edited = generated.Replace("return new Customer();", "return new Customer { Vip = true };");

        var result = ProtectedRegionMerger.TransformRegions(edited, known, body => body.Replace("Customer", "Client"));

        Assert.Contains("return new Client { Vip = true };", result.Content);
        Assert.Equal(known["handler-body"], result.RegionHashes["handler-body"]);
        Assert.DoesNotContain("services", ProtectedRegionMerger.EditedRegions(result.Content, result.RegionHashes));
    }
}
