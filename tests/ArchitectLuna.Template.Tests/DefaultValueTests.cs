using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/015, gap 9: a field left out of Create gets its `default`; a read-only one starts with it.</summary>
public sealed class DefaultValueTests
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
                  - { name: Currency, type: string, default: USD }
                  - Name: string
                  - { name: Status, type: enum, values: [Available, Rented], default: Rented }
                  - { name: DailyRate, type: decimal, default: 12.50 }
                  - { name: Weight, type: long?, default: -5 }
                  - { name: IsActive, type: bool, default: true }
                  - { name: Hours, type: int, default: 3, readOnly: true }
            commands:
              - name: RentMachine
                kind: update
                fields:
                  - { name: Days, type: int, default: 1 }
                  - Customer: string
        """;

    private const string Status = "global::Rental.Domain.Enums.MachineStatus";

    [Theory]
    [MemberData(nameof(ReadOnlyFieldTests.Combinations), MemberType = typeof(ReadOnlyFieldTests))]
    public void CreateFillsItIn_AndUpdateInsistsOnAValue(string adapter, string persistence)
    {
        var files = Generate(adapter, persistence);

        var entity = Content(files, "/Machine.cs");
        Assert.Contains("public string Currency { get; set; } = \"USD\";", entity);
        Assert.Contains($"public {Status} Status {{ get; set; }} = {Status}.Rented;", entity);
        Assert.Contains("public int Hours { get; set; } = 3;", entity);

        // Optional parameters have to come last.
        Assert.Contains($"(string Name, string Currency = \"USD\", {Status} Status = {Status}.Rented, decimal DailyRate = 12.50m, long? Weight = -5L, bool IsActive = true);", Content(files, "/CreateMachineRequest.cs"));
        Assert.Contains("(string Customer, int Days = 1);", Content(files, "/RentMachineRequest.cs"));

        const string Required = "[property: System.Text.Json.Serialization.JsonRequired] ";
        Assert.Contains($"({Required}string Currency, string Name, {Required}{Status} Status, {Required}decimal DailyRate, {Required}long? Weight, {Required}bool IsActive);", Content(files, "/UpdateMachineRequest.cs"));
        Assert.DoesNotContain("JsonRequired", Content(files, "/UpdateMachineCommand.cs"));
    }

    [Fact]
    public void EfCore_GivesExistingRowsTheDefault_AndStillSavesFalse()
    {
        var configuration = Content(Generate("mediator", "efcore-postgres"), "/MachineConfiguration.cs");
        Assert.Contains("builder.Property(x => x.IsActive).HasDefaultValue(true).ValueGeneratedNever();", configuration);
        Assert.Contains($"builder.Property(x => x.Status).HasConversion<string>().HasDefaultValue({Status}.Rented).ValueGeneratedNever();", configuration);
        Assert.Contains("builder.Property(x => x.Hours).HasDefaultValue(3).ValueGeneratedNever();", configuration);
        Assert.DoesNotContain("x.Name)", configuration);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("null")]
    [InlineData("~")]
    [InlineData("true")]
    [InlineData("007")]
    [InlineData("say \"hi\": \\ # {x}")]
    public void TextSurvivesTheModelFileAndTheExportedSpec_AndIsAChange(string text)
    {
        var yaml = Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "in-memory");
        var model = GenerationTestHarness.ModelFrom(yaml.Replace("default: USD", $"default: '{text}'"));
        var saved = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        Assert.Equal(text, saved.Features[0].Entities[0].Fields[0].Default);

        var exported = GenerationTestHarness.ModelFrom(SpecWriter.Write(SpecExporter.Export(saved, "in-memory", "net10.0", "slnx")));
        Assert.True(SpecDiff.Compare(model, exported).IsEmpty);
        Assert.Contains("Machine.Currency", Assert.Single(SpecDiff.Compare(model, GenerationTestHarness.ModelFrom(yaml.Replace("default: USD", "default: EUR"))).Changed));
    }

    [Theory]
    [InlineData("default: 12.50", "default: cheap", "'cheap' isn't a decimal")]
    [InlineData("default: -5", "default: 1.5", "'1.5' isn't a long")]
    [InlineData("default: 3,", "default: 3000000000,", "'3000000000' isn't an int")]
    [InlineData("default: true", "default: yes", "'yes' isn't a bool")]
    [InlineData("default: Rented", "default: Broken", "'Broken' isn't one of Available, Rented")]
    [InlineData("default: USD", "default: ", "default is empty")]
    [InlineData("default: USD", "default: ' '", "default is empty")]
    [InlineData("- Name: string", "- { name: Since, type: DateOnly, default: 2026-01-01 }", "can't have a default")]
    [InlineData("default: USD", "default: USD, unique: true", "is unique, so it can't have a default")]
    public void Mistakes_AreExplained(string from, string to, string expected)
    {
        Assert.Contains(from, Yaml);
        var loaded = SpecLoader.Load(Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "marten").Replace(from, to), SpecApplier.Vocabulary);
        var errors = loaded.Success ? SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.Marten).Errors : loaded.Errors;
        Assert.Contains(errors, e => e.Contains(expected));
    }

    [Fact]
    public void AFieldThatUsesAnEnumByName_CanHaveADefault()
    {
        var yaml = Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "marten").Replace("- Name: string", "- { name: Before, type: MachineStatus?, default: Available }");
        Assert.Contains($"{Status}? Before = {Status}.Available", Content(GenerationRunner.Produce(GenerationTestHarness.ModelFrom(yaml)), "/CreateMachineRequest.cs"));
    }

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith(name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string persistence) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence)));
}
