using ArchitectLuna.Adapters.Mediator;
using ArchitectLuna.Adapters.Wolverine;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Packs;
using ArchitectLuna.Template.Tests.Infrastructure;
using ArchitectLuna.Templates;
using Xunit;

namespace ArchitectLuna.Template.Tests.Packs;

/// <summary>
/// SPIKE for docs/plans/008-template-packs-and-language-neutral-core.md: the riskiest point of the
/// pack design is overriding one built-in template from a pack folder outside the tool without
/// changing anything else. These tests prove: no pack means byte-identical output; a pack that
/// overrides the validator template changes only validator files; a pack shipping a template that
/// matches nothing is rejected; a typo in a pack template fails loudly; the content hash moves only
/// when the pack's content does.
/// </summary>
public sealed class TemplatePackSpikeTests : IDisposable
{
    private const string OverriddenValidator = """
        using FluentValidation;

        namespace {{ namespace }};

        // Acme house rule: every validator stops at the first failure per property.
        public sealed class {{ validator_name }} : AbstractValidator<{{ message_name }}>
        {
            public {{ validator_name }}()
            {
                RuleLevelCascadeMode = CascadeMode.Stop;
                {{~ for field in fields ~}}
                {{~ if field.rules.size > 0 ~}}
                RuleFor(x => x.{{ field.name }}){{ for rule in field.rules }}.{{ rule }}{{ end }};
                {{~ end ~}}
                {{~ end ~}}
            }
        }
        """;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "luna-pack-spike-" + Guid.NewGuid().ToString("N"));
    private readonly EmbeddedTemplateProvider _builtIn = new();

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void BuiltInTemplateKeys_AreListed()
    {
        Assert.Contains("Shared/Validator.cs.sbn", _builtIn.Keys);
        Assert.Contains("Mediator/Handler.cs.sbn", _builtIn.Keys);
        Assert.Contains("Wolverine/Message.cs.sbn", _builtIn.Keys);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void NoPacks_OutputIsByteIdentical(string adapter)
    {
        var expected = Generate(adapter, templates: null);
        var actual = Generate(adapter, new LayeredTemplateProvider(_builtIn, Array.Empty<TemplatePack>()));

        AssertSameFiles(expected, actual, allowedToDiffer: _ => false);
    }

    [Theory]
    [InlineData("mediator")]
    [InlineData("wolverine")]
    public void PackOverridingValidator_ChangesOnlyValidatorFiles(string adapter)
    {
        var pack = WritePack("acme-api", "1.0.0", ("Shared/Validator.cs.sbn", OverriddenValidator));
        var templates = new LayeredTemplateProvider(_builtIn, new[] { TemplatePack.Load(pack, _builtIn.Keys) });

        var baseline = Generate(adapter, templates: null);
        var withPack = Generate(adapter, templates);

        var validators = AssertSameFiles(baseline, withPack, allowedToDiffer: p => p.EndsWith("Validator.cs", StringComparison.Ordinal));
        Assert.NotEmpty(validators);
        Assert.All(validators, path => Assert.Contains("RuleLevelCascadeMode = CascadeMode.Stop;", GenerationTestHarness.ContentOf(withPack, path)));
    }

    [Fact]
    public void LaterPack_WinsOverEarlierPack()
    {
        var first = TemplatePack.Load(WritePack("acme-core", "1.0.0", ("Shared/Validator.cs.sbn", "// first {{ validator_name }}")), _builtIn.Keys);
        var second = TemplatePack.Load(WritePack("acme-billing", "2.1.0", ("Shared/Validator.cs.sbn", "// second {{ validator_name }}")), _builtIn.Keys);
        var templates = new LayeredTemplateProvider(_builtIn, new[] { first, second });

        Assert.Equal("acme-billing", templates.Owner("Shared", "Validator.cs.sbn")!.Id);
        Assert.Null(templates.Owner("Shared", "QueryEndpoint.cs.sbn"));
        Assert.Equal("// second {{ validator_name }}", templates.GetTemplate("Shared", "Validator.cs.sbn"));
    }

    [Fact]
    public void PackShippingUnknownTemplate_IsRejected()
    {
        var pack = WritePack("acme-api", "1.0.0", ("Shared/Validatr.cs.sbn", OverriddenValidator));

        var ex = Assert.Throws<TemplatePackException>(() => TemplatePack.Load(pack, _builtIn.Keys));
        Assert.Contains("Shared/Validatr.cs.sbn does not match a built-in template", ex.Message);
    }

    [Theory]
    [InlineData("", "1.0.0", "'id' is required")]
    [InlineData("acme-api", "1.0", "'version' must be a semantic version")]
    public void InvalidManifest_IsRejected(string id, string version, string expected)
    {
        var pack = WritePack(id, version);

        var ex = Assert.Throws<TemplatePackException>(() => TemplatePack.Load(pack, _builtIn.Keys));
        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public void PackExtendingUnknownBase_IsRejected()
    {
        var pack = WritePack("acme-api", "1.0.0", extends: "java-spring@^1");

        var ex = Assert.Throws<TemplatePackException>(() => TemplatePack.Load(pack, _builtIn.Keys));
        Assert.Contains("only base pack available is 'dotnet-api'", ex.Message);
    }

    [Fact]
    public void TypoInPackTemplate_FailsLoudly_WhileBuiltInTemplatesStayLenient()
    {
        var typo = OverriddenValidator.Replace("{{ validator_name }}()", "{{ validator_nme }}()", StringComparison.Ordinal);
        var pack = TemplatePack.Load(WritePack("acme-api", "1.0.0", ("Shared/Validator.cs.sbn", typo)), _builtIn.Keys);
        var templates = new LayeredTemplateProvider(_builtIn, new[] { pack });

        var ex = Assert.Throws<InvalidOperationException>(() => Generate("mediator", templates));
        Assert.Contains("Shared/Validator.cs.sbn", ex.Message);
        Assert.Contains("validator_nme", ex.Message);
    }

    [Fact]
    public void ContentHash_IsStable_AndChangesWithContent()
    {
        var a = TemplatePack.Load(WritePack("acme-api", "1.0.0", ("Shared/Validator.cs.sbn", OverriddenValidator)), _builtIn.Keys);
        var sameContentElsewhere = TemplatePack.Load(WritePack("acme-api", "1.0.0", ("Shared/Validator.cs.sbn", OverriddenValidator.Replace("\n", "\r\n", StringComparison.Ordinal))), _builtIn.Keys);
        var edited = TemplatePack.Load(WritePack("acme-api", "1.0.0", ("Shared/Validator.cs.sbn", OverriddenValidator + "\n// edited")), _builtIn.Keys);

        Assert.Equal(a.ContentHash, sameContentElsewhere.ContentHash);
        Assert.NotEqual(a.ContentHash, edited.ContentHash);
        Assert.Equal(64, a.ContentHash.Length);
    }

    [Fact]
    public void WorkspacePacksFile_LoadsPacksInOrder()
    {
        var solution = Path.Combine(_root, "solution");
        Directory.CreateDirectory(Path.Combine(solution, ".architect"));
        var core = WritePack("acme-core", "1.0.0", ("Shared/Validator.cs.sbn", OverriddenValidator));
        var billing = WritePack("acme-billing", "1.2.0", ("Shared/Record.cs.sbn", "// {{ name }}"));
        File.WriteAllText(Path.Combine(solution, ".architect", WorkspacePacks.FileName), $"""
            packs:
              - path: {Path.GetRelativePath(solution, core)}
              - path: {Path.GetRelativePath(solution, billing)}
            """);

        var packs = WorkspacePacks.Load(solution, _builtIn.Keys);

        Assert.Equal(new[] { "acme-core", "acme-billing" }, packs.Select(p => p.Id));
        Assert.Empty(WorkspacePacks.Load(Path.Combine(_root, "no-packs-here"), _builtIn.Keys));
    }

    private static IReadOnlyList<GeneratedFile> Generate(string adapterName, ITemplateProvider? templates)
    {
        var persistence = GenerationTestHarness.Persistence("in-memory");
        IFrameworkAdapter adapter = adapterName == "mediator"
            ? new MediatorAdapter(persistence, templates)
            : new WolverineAdapter(persistence, templates);
        var context = GenerationTestHarness.CleanArchitectureContext();
        var feature = GenerationTestHarness.InvoiceFeature();

        var files = new List<GeneratedFile>();
        foreach (var apiStyle in new[] { ApiStyle.MinimalApi, ApiStyle.Controllers })
        {
            files.AddRange(feature.Commands.SelectMany(c => adapter.GenerateCommand(context, feature, c, apiStyle)).Select(f => f with { RelativePath = $"{apiStyle}/{f.RelativePath}" }));
            files.AddRange(feature.Queries.SelectMany(q => adapter.GenerateQuery(context, feature, q, apiStyle)).Select(f => f with { RelativePath = $"{apiStyle}/{f.RelativePath}" }));
        }

        return files;
    }

    /// <returns>The paths that differ (all of which passed <paramref name="allowedToDiffer"/>).</returns>
    private static IReadOnlyList<string> AssertSameFiles(IReadOnlyList<GeneratedFile> expected, IReadOnlyList<GeneratedFile> actual, Func<string, bool> allowedToDiffer)
    {
        Assert.Equal(expected.Select(f => f.RelativePath), actual.Select(f => f.RelativePath));
        var differing = new List<string>();
        foreach (var (e, a) in expected.Zip(actual))
        {
            if (e.Content == a.Content)
            {
                continue;
            }

            Assert.True(allowedToDiffer(e.RelativePath), $"'{e.RelativePath}' changed but should be byte-identical.");
            differing.Add(e.RelativePath);
        }

        return differing;
    }

    private string WritePack(string id, string version, params (string Key, string Text)[] templates) =>
        WritePack(id, version, extends: "dotnet-api@^1", templates);

    private string WritePack(string id, string version, string extends, params (string Key, string Text)[] templates)
    {
        var dir = Path.Combine(_root, "packs", (string.IsNullOrEmpty(id) ? "no-id" : id) + "-" + Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, TemplatePack.ManifestFileName), $"""
            id: {(string.IsNullOrEmpty(id) ? "\"\"" : id)}
            version: "{version}"
            extends: "{extends}"
            """);
        foreach (var (key, text) in templates)
        {
            var path = Path.Combine(dir, TemplatePack.TemplatesFolder, key.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        return dir;
    }
}
