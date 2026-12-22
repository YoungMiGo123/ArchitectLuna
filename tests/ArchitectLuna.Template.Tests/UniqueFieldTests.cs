using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/015, gap 15: `unique: true` gives an index in the database and a 409 on Create and Update.</summary>
public sealed class UniqueFieldTests
{
    private const string Yaml = """
        solution: Rental
        adapter: ADAPTER
        persistence: PERSISTENCE
        features:
          - name: Machines
            entities:
              - name: Machine
                fields:
                  - Name: string
                  - name: SerialNumber
                    type: string
                    unique: true
                  - name: Tag
                    type: int?
                    unique: true
                  - name: LedgerId
                    type: Guid?
                    unique: true
                    readOnly: true
              - name: Part
                behaviours: [softDelete]
                fields:
                  - name: Code
                    type: string
                    unique: true
                  - name: Barcode
                    type: string?
                    unique: true
        """;

    [Theory]
    [MemberData(nameof(ReadOnlyFieldTests.Combinations), MemberType = typeof(ReadOnlyFieldTests))]
    public void CreateAndUpdate_AnswerAConflict(string adapter, string persistence)
    {
        var files = Generate(adapter, persistence);
        var create = Content(files, "CreateMachineHandler.cs");
        var update = Content(files, "UpdateMachineHandler.cs");

        foreach (var (handler, operation) in new[] { (create, "CreateMachine"), (update, "UpdateMachine") })
        {
            Assert.Contains($"return Result<{operation}Result>.Failure(Error.Conflict(\"Another Machine already has this SerialNumber.\"));", handler);
            Assert.Contains("if (message.Tag is not null && ", handler);
            Assert.DoesNotContain("LedgerId", handler);
        }

        Assert.Contains("(x => x.SerialNumber == message.SerialNumber", create);
        Assert.Contains("(x => x.Id != message.Id && x.SerialNumber == message.SerialNumber", update);
        Assert.True(update.IndexOf("Error.Conflict", StringComparison.Ordinal) < update.IndexOf("entity.Name = ", StringComparison.Ordinal), "checked before anything changes");
    }

    [Fact]
    public void Postgres_LeavesSoftDeletedRowsOutOfTheIndex()
    {
        var files = Generate("mediator", "efcore-postgres");
        Assert.Contains("builder.HasIndex(x => x.SerialNumber).IsUnique();", Content(files, "MachineConfiguration.cs"));
        Assert.Contains("builder.HasIndex(x => x.LedgerId).IsUnique();", Content(files, "MachineConfiguration.cs"));
        Assert.Contains("builder.HasIndex(x => x.Code).IsUnique().HasFilter(\"NOT \\\"IsDeleted\\\"\");", Content(files, "PartConfiguration.cs"));
    }

    [Fact]
    public void SqlServer_AlsoAllowsSeveralEmptyValues()
    {
        var files = Generate("mediator", "efcore-sqlserver");

        // EF Core adds the IS NOT NULL filter itself, unless there is another filter.
        Assert.Contains("builder.HasIndex(x => x.Tag).IsUnique();", Content(files, "MachineConfiguration.cs"));
        Assert.Contains("builder.HasIndex(x => x.Code).IsUnique().HasFilter(\"[IsDeleted] = 0\");", Content(files, "PartConfiguration.cs"));
        Assert.Contains("builder.HasIndex(x => x.Barcode).IsUnique().HasFilter(\"[IsDeleted] = 0 AND [Barcode] IS NOT NULL\");", Content(files, "PartConfiguration.cs"));
    }

    [Fact]
    public void Marten_HasIndexesToo()
    {
        var files = Generate("wolverine", "marten");
        var registration = Content(files, "PersistenceRegistration.cs");
        Assert.Contains("options.Schema.For<Machine>().Index(x => x.SerialNumber, index => index.IsUnique = true);", registration);
        Assert.Contains("options.Schema.For<Part>().Index(x => x.Code, index =>", registration);
        Assert.Contains("IsDeleted", registration);
        Assert.Contains(".Where(x => !x.IsDeleted)", Content(files, "CreatePartHandler.cs"));
    }

    [Fact]
    public void WithoutTheKey_NothingChanges()
    {
        var plain = string.Join("\n", Yaml.Split('\n').Where(l => !l.Contains("unique:")));
        var files = GenerationRunner.Produce(GenerationTestHarness.ModelFrom(plain.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "marten")));
        Assert.DoesNotContain(files, f => f.Content.Contains("IsUnique") || f.Content.Contains("Error.Conflict("));
    }

    [Fact]
    public void SurvivesTheModelFileAndTheExportedSpec_AndIsAChange()
    {
        var yaml = Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "in-memory");
        var model = GenerationTestHarness.ModelFrom(yaml);
        var saved = ModelSerializer.Serialize(model);
        Assert.DoesNotContain("unique: false", saved);

        var exported = SpecWriter.Write(SpecExporter.Export(ModelSerializer.Deserialize(saved), "in-memory", "net10.0", "slnx"));
        Assert.Contains("unique: true", exported);
        Assert.True(SpecDiff.Compare(model, GenerationTestHarness.ModelFrom(exported)).IsEmpty);

        var without = GenerationTestHarness.ModelFrom(yaml.Replace("type: Guid?\n            unique: true", "type: Guid?"));
        Assert.Contains("LedgerId", Assert.Single(SpecDiff.Compare(model, without).Changed));
    }

    [Fact]
    public void AList_CannotBeUnique()
    {
        var spec = SpecLoader.Load(Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "marten").Replace("type: int?", "type: int[]"), SpecApplier.Vocabulary).Spec!;
        Assert.Contains("field 'Tag' can't be unique", Assert.Single(SpecModelBuilder.Build(spec, PersistenceProvider.Marten).Errors));
    }

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string persistence) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence)));
}
