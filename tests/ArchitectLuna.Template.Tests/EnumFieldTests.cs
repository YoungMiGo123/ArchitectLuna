using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/015, gap 14: `type: enum` gives a C# enum that is stored, sent and accepted as text.</summary>
public sealed class EnumFieldTests
{
    private const string Yaml = """
        solution: Rental
        adapter: ADAPTER
        persistence: PERSISTENCE
        architecture: ARCHITECTURE
        features:
          - name: Machines
            entities:
              - name: Machine
                fields:
                  - Name: string
                  - name: Status
                    type: enum
                    values: [Available, Rented, Retired]
                  - name: Fuel
                    type: enum?
                    values: [Diesel, Electric]
            commands:
              - name: RetireMachine
                kind: update
                fields:
                  - name: Reason
                    type: enum
                    values: [Worn, Sold]
                  - PreviousStatus: MachineStatus
            queries:
              - name: FindMachines
                params: [Status: MachineStatus?]
                returns: Machine
                collection: true
              - name: CountMachines
                returns: [Status: MachineStatus, Total: int]
                collection: true
        """;

    private const string Status = "global::Rental.Domain.Enums.MachineStatus";

    [Theory]
    [MemberData(nameof(ReadOnlyFieldTests.Combinations), MemberType = typeof(ReadOnlyFieldTests))]
    public void EveryTypeUsesTheOneEnum(string adapter, string persistence)
    {
        var files = Generate(adapter, persistence);

        var declared = Content(files, "Enums/MachineStatus.cs");
        Assert.Contains("[JsonConverter(typeof(JsonStringEnumConverter<MachineStatus>))]", declared);
        Assert.Contains("public enum MachineStatus", declared);
        Assert.Contains("Available = 1,", declared); // a left-out value (0) is then not a valid one

        Assert.Contains($"public {Status} Status {{ get; set; }}", Content(files, "/Machine.cs"));
        Assert.Contains("MachineFuel? Fuel", Content(files, "/CreateMachineRequest.cs"));
        foreach (var file in new[] { "CreateMachineRequest", "CreateMachineCommand", "UpdateMachineRequest", "GetMachineByIdResult", "GetAllMachinesResponse", "FindMachinesResponse", "CountMachinesResult" })
        {
            Assert.Contains($"{Status} Status", Content(files, $"/{file}.cs"));
        }

        Assert.Contains($"{Status}? Status", Content(files, "/FindMachinesQuery.cs"));
        Assert.Contains("global::Rental.Domain.Enums.RetireMachineReason Reason", Content(files, "/RetireMachineRequest.cs"));
        Assert.Contains($"{Status} PreviousStatus", Content(files, "/RetireMachineRequest.cs"));
        Assert.Contains("using Rental.Domain.Enums;", Content(files, "/RetireMachineHandler.cs"));

        Assert.Contains("RuleFor(x => x.Status).IsInEnum().WithMessage(\"Use one of: Available, Rented, Retired.\");", Content(files, "/CreateMachineValidator.cs"));
        Assert.Contains("RuleFor(x => x.PreviousStatus).IsInEnum()", Content(files, "/RetireMachineValidator.cs"));
        Assert.DoesNotContain(files, f => f.Content.Contains(" enum ") && f.Content.Contains("(enum "));
    }

    [Theory]
    [InlineData("none", "clean-architecture", "src/Rental.Domain/Enums/MachineStatus.cs")]
    [InlineData("marten", "vertical-slice", "src/Rental.Api/Persistence/Enums/MachineStatus.cs")]
    public void TheEnumLivesWithTheEntities(string persistence, string architecture, string path) =>
        Assert.Contains(Generate("mediator", persistence, architecture), f => f.RelativePath == path);

    [Theory]
    [InlineData("efcore-postgres")]
    [InlineData("efcore-sqlserver")]
    public void EfCore_StoresText_AndGivesExistingRowsAValidValue(string persistence)
    {
        var configuration = Content(Generate("mediator", persistence), "/MachineConfiguration.cs");
        Assert.Contains($"builder.Property(x => x.Status).HasConversion<string>().HasDefaultValue({Status}.Available).ValueGeneratedNever();", configuration);
        Assert.Contains("builder.Property(x => x.Fuel).HasConversion<string>();", configuration);
    }

    [Fact]
    public void Marten_StoresAndQueriesText()
    {
        Assert.Contains("options.UseSystemTextJsonForSerialization(Weasel.Core.EnumStorage.AsString);", Content(Generate("wolverine", "marten"), "/PersistenceRegistration.cs"));

        var plain = GenerationTestHarness.ModelFrom("solution: Rental\npersistence: marten\nfeatures:\n  - name: Machines\n    entities:\n      - name: Machine\n        fields: [Name: string]");
        Assert.DoesNotContain("EnumStorage", Content(GenerationRunner.Produce(plain), "/PersistenceRegistration.cs"));
    }

    [Fact]
    public void SurvivesTheModelFileAndTheExportedSpec_AndIsAChange()
    {
        var yaml = Text("mediator", "in-memory", "clean-architecture").Replace("Diesel, Electric", "No, Yes");
        var model = GenerationTestHarness.ModelFrom(yaml);
        var saved = ModelSerializer.Serialize(model);
        var exported = SpecWriter.Write(SpecExporter.Export(ModelSerializer.Deserialize(saved), "in-memory", "net10.0", "slnx"));

        Assert.Contains("values: [Available, Rented, Retired]", exported);
        Assert.True(SpecDiff.Compare(model, GenerationTestHarness.ModelFrom(exported)).IsEmpty);
        Assert.Contains("Machine.Status", Assert.Single(SpecDiff.Compare(model, GenerationTestHarness.ModelFrom(yaml.Replace("Rented, ", "Rented, Broken, "))).Changed));
    }

    [Theory]
    [InlineData("            values: [Worn, Sold]", "", "has type enum, so list its values")]
    [InlineData("[Worn, Sold]", "[]", "has type enum, so list its values")]
    [InlineData("[Worn, Sold]", "[Worn, worn]", "'worn' is listed twice")]
    [InlineData("[Worn, Sold]", "[Worn out, Sold]", "'Worn out' can't be a value")]
    [InlineData("[Worn, Sold]", "[new, Sold]", "'new' can't be a value")]
    [InlineData("type: enum?", "type: string", "its type is 'string'")]
    [InlineData("params: [Status: MachineStatus?]", "params: [Status: enum]", "use the name of an enum")]
    [InlineData("- name: Machine\n", "- name: MachineStatus\n        fields: [Name: string]\n      - name: Machine\n", "enum 'MachineStatus' has the same name as an entity")]
    [InlineData("- name: Machine\n", "- name: Mach\n        fields: [{ name: ineStatus, type: enum, values: [A] }]\n      - name: Machine\n", "two enums would be called 'MachineStatus'")]
    public void Mistakes_AreExplained(string from, string to, string expected)
    {
        var yaml = Text("mediator", "marten", "clean-architecture");
        Assert.Contains(from, yaml);
        var loaded = SpecLoader.Load(yaml.Replace(from, to), SpecApplier.Vocabulary);
        var errors = loaded.Success ? SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.Marten).Errors : loaded.Errors;
        Assert.Contains(errors, e => e.Contains(expected));
    }

    private static string Text(string adapter, string persistence, string architecture) =>
        Yaml.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence).Replace("ARCHITECTURE", architecture);

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith(name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string persistence, string architecture = "clean-architecture") =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Text(adapter, persistence, architecture)));
}
