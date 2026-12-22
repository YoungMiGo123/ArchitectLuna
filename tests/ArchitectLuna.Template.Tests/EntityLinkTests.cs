using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>docs/plans/014, gap 5: `references` makes Create and Update check that the linked entity exists.</summary>
public sealed class EntityLinkTests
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
                  - name: CustomerId
                    type: Guid
                    references: Customer
                  - name: RoomId
                    type: Guid?
                    references: Room
          - name: Customers
            entities:
              - name: Customer
                behaviours: [softDelete]
                fields: [Name: string]
              - name: Room
                fields: [Name: string]
        """;

    [Theory]
    [MemberData(nameof(ReadOnlyFieldTests.Combinations), MemberType = typeof(ReadOnlyFieldTests))]
    public void CreateAndUpdate_CheckEachLink_AndSkipAnEmptyOptionalOne(string adapter, string persistence)
    {
        var files = Generate(adapter, persistence);
        foreach (var operation in new[] { "CreateAppointment", "UpdateAppointment" })
        {
            var handler = Content(files, $"{operation}Handler.cs");
            Assert.Contains($"return Result<{operation}Result>.Failure(Error.Validation($\"Customer '{{message.CustomerId}}' was not found.\"));", handler);
            Assert.Contains("if (message.RoomId is not null && ", handler);
            Assert.True(handler.IndexOf("Room '", StringComparison.Ordinal) < handler.IndexOf(operation[0] == 'C' ? "new Appointment" : "entity.CustomerId = ", StringComparison.Ordinal), "links are checked before anything changes");
        }
    }

    [Theory]
    [MemberData(nameof(ReadOnlyFieldTests.Combinations), MemberType = typeof(ReadOnlyFieldTests))]
    public void DeletingARowOthersPointTo_IsAConflict_UnlessItIsOnlyMarked(string adapter, string persistence)
    {
        var files = Generate(adapter, persistence);
        Assert.Contains("Error.Conflict($\"Room '{message.Id}' is still used by Appointment.\")", Content(files, "DeleteRoomHandler.cs"));
        Assert.DoesNotContain("Conflict", Content(files, "DeleteCustomerHandler.cs"));
        Assert.DoesNotContain("Conflict", Content(files, "DeleteAppointmentHandler.cs"));
    }

    [Fact]
    public void Marten_DoesNotAcceptASoftDeletedTarget()
    {
        // EF Core's query filter and the in-memory store already leave those out.
        var handler = Content(Generate("wolverine", "marten"), "CreateAppointmentHandler.cs");
        Assert.Contains("LoadAsync<Customer>(message.CustomerId, cancellationToken) is not { IsDeleted: false }", handler);
        Assert.Contains("LoadAsync<Room>(message.RoomId.Value, cancellationToken) is null", handler);
    }

    [Fact]
    public void EfCore_AddsAForeignKey()
    {
        var configuration = Content(Generate("mediator", "efcore-postgres"), "AppointmentConfiguration.cs");
        Assert.Contains("builder.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);", configuration);
        Assert.Contains("builder.HasOne<Room>().WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Restrict);", configuration);
    }

    [Fact]
    public void WithoutTheKey_NothingChanges()
    {
        var plain = string.Join("\n", Yaml.Split('\n').Where(l => !l.Contains("references:")));
        var files = GenerationRunner.Produce(GenerationTestHarness.ModelFrom(plain.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "efcore-postgres")));
        Assert.DoesNotContain(files, f => f.RelativePath.EndsWith("Handler.cs", StringComparison.Ordinal) && (f.Content.Contains("Error.Validation(") || f.Content.Contains("Error.Conflict(")));
        Assert.DoesNotContain("HasOne", Content(files, "AppointmentConfiguration.cs"));
    }

    [Fact]
    public void SurvivesTheModelFileAndTheExportedSpec()
    {
        var model = GenerationTestHarness.ModelFrom(Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "in-memory"));
        var reloaded = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        var exported = SpecWriter.Write(SpecExporter.Export(reloaded, "in-memory", "net10.0", "slnx"));
        Assert.Contains("references: Customer", exported);
        Assert.True(SpecDiff.Compare(model, GenerationTestHarness.ModelFrom(exported)).IsEmpty);
    }

    [Theory]
    [InlineData("references: Customer", "references: Client", "'Client' is not an entity")]
    [InlineData("type: Guid?", "type: int", "must be Guid or Guid?")]
    public void Mistakes_AreExplained(string from, string to, string expected)
    {
        var spec = SpecLoader.Load(Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "marten").Replace(from, to), SpecApplier.Vocabulary).Spec!;
        Assert.Contains(expected, Assert.Single(SpecModelBuilder.Build(spec, PersistenceProvider.Marten).Errors));
    }

    [Fact]
    public void OneFeatureFileOnItsOwn_MayPointAtAnEntityInAnother()
    {
        var spec = SpecLoader.Load(Yaml.Replace("ADAPTER", "mediator").Replace("PERSISTENCE", "marten"), SpecApplier.Vocabulary).Spec!;
        spec = spec with { Features = new[] { spec.Features[0] } };
        Assert.False(SpecModelBuilder.Build(spec, PersistenceProvider.Marten).Success);
        Assert.True(SpecModelBuilder.Build(spec, PersistenceProvider.Marten, isWholeSolution: false).Success);
    }

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string persistence) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Yaml.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence)));
}
