using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/014, gap 4: a read-only field is stored and returned, but Create and Update can't touch it.</summary>
public sealed class ReadOnlyFieldTests
{
    private const string Yaml = """
        solution: Clinic
        adapter: ADAPTER
        persistence: PERSISTENCE
        features:
          - name: Appointments
            entities:
              - name: Appointment
                fields:
                  - Room: string
                  - name: CancelledAt
                    type: DateTimeOffset?
                    readOnly: true
        """;

    [Theory]
    [MemberData(nameof(Combinations))]
    public void OnlyReadsAndTheEntityHaveIt(string adapter, string persistence)
    {
        var files = GenerationRunner.Produce(Build(Yaml.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence)));
        string[] With(string text) => files.Where(f => f.Content.Contains(text)).Select(f => f.RelativePath).ToArray();

        var mentions = With("CancelledAt");
        Assert.Contains(mentions, p => p.EndsWith("/GetAppointmentByIdResponse.cs", StringComparison.Ordinal));
        Assert.Contains(mentions, p => p.EndsWith("/GetAllAppointmentsResponse.cs", StringComparison.Ordinal));
        Assert.Contains(mentions, p => p.EndsWith("/Appointment.cs", StringComparison.Ordinal));
        Assert.DoesNotContain(mentions, p => p.Contains("/CreateAppointment") || p.Contains("/UpdateAppointment"));
        Assert.Contains(With("Room"), p => p.EndsWith("/UpdateAppointmentHandler.cs", StringComparison.Ordinal));
    }

    public static TheoryData<string, string> Combinations()
    {
        var data = new TheoryData<string, string>();
        foreach (var adapter in new[] { "mediator", "wolverine" })
        {
            foreach (var persistence in new[] { "in-memory", "efcore-postgres", "efcore-sqlserver", "marten" })
            {
                data.Add(adapter, persistence);
            }
        }

        return data;
    }

    [Fact]
    public void SurvivesTheModelFileAndTheExportedSpec_AndIsAChange()
    {
        var yaml = Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "in-memory");
        var model = Build(yaml);
        var reloaded = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        var exported = SpecWriter.Write(SpecExporter.Export(reloaded, "in-memory", "net10.0", "slnx"));

        Assert.Contains("readOnly: true", exported);
        Assert.True(SpecDiff.Compare(model, Build(exported)).IsEmpty);
        Assert.Contains("CancelledAt", Assert.Single(SpecDiff.Compare(model, Build(yaml.Replace("            readOnly: true", ""))).Changed));
    }

    [Theory]
    [InlineData("readOnly: true", "readOnly: true\n            rules: [NotEmpty()]", "never checked")]
    [InlineData("readOnly: true", "readOnly: yes", "true or false")]
    [InlineData("    entities:\n      - name: Appointment\n", "    commands:\n      - name: Cancel\n", "unknown key 'readOnly'")]
    public void Mistakes_AreExplained(string from, string to, string expected)
    {
        var yaml = Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "in-memory");
        Assert.Contains(from, yaml);
        var loaded = SpecLoader.Load(yaml.Replace(from, to), SpecApplier.Vocabulary);
        var errors = loaded.Success ? SpecModelBuilder.Build(loaded.Spec!, PersistenceProvider.InMemory).Errors : loaded.Errors;
        Assert.Contains(errors, e => e.Contains(expected));
    }

    private static ArchitectModel Build(string yaml) => GenerationTestHarness.ModelFrom(yaml);
}
