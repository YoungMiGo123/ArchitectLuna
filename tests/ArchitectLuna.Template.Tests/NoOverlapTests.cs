using ArchitectLuna.Cli.Scaffolding;
using ArchitectLuna.Core.Generation;
using ArchitectLuna.Core.Model;
using ArchitectLuna.Core.Spec;
using ArchitectLuna.Core.Yaml;
using ArchitectLuna.Template.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.Template.Tests;

/// <summary>
/// Story 8.1 (docs/plans/022-no-overlapping-periods.md): <c>noOverlap</c> keeps two rows' periods apart, with a
/// 409 that names the row in the way and a guarantee under load from every provider.
/// </summary>
public sealed class NoOverlapTests
{
    private const string Yaml = """
        solution: Workshop
        adapter: ADAPTER
        persistence: PERSISTENCE
        features:
          - name: Machines
            entities:
              - name: Machine
                fields: [Name: string]
          - name: Bookings
            entities:
              - name: Booking
                behaviours: [softDelete]
                noOverlap: { from: StartsAt, to: EndsAt, per: MachineId }
                fields:
                  - { name: MachineId, type: Guid, references: Machine }
                  - StartsAt: DateTimeOffset
                  - EndsAt: DateTimeOffset?
        """;

    [Theory]
    [MemberData(nameof(ReadOnlyFieldTests.Combinations), MemberType = typeof(ReadOnlyFieldTests))]
    public void CreateAndUpdate_RefuseABackwardsPeriod_AndOneThatOverlaps(string adapter, string persistence)
    {
        var files = Generate(adapter, persistence);
        foreach (var operation in new[] { "CreateBooking", "UpdateBooking" })
        {
            var handler = Content(files, $"{operation}Handler.cs");
            Assert.Contains("if (message.EndsAt is not null && message.EndsAt <= message.StartsAt)", handler);
            Assert.Contains("Error.Validation(\"EndsAt must be after StartsAt.\")", handler);
            Assert.Contains("var overlapEnd = message.EndsAt ?? DateTimeOffset.MaxValue;", handler);
            Assert.Contains("x.MachineId == message.MachineId && ", handler);
            Assert.Contains("x.StartsAt < overlapEnd && (x.EndsAt == null || message.StartsAt < x.EndsAt)", handler);
            Assert.Contains("Error.Conflict($\"Booking '{overlapping.Id}' already takes {overlapping.StartsAt:O} to {overlapping.EndsAt?.ToString(\"O\") ?? \"no end\"} for the same MachineId, which overlaps this one.\")", handler);
            Assert.Equal(operation == "UpdateBooking", handler.Contains("x.Id != message.Id && ", StringComparison.Ordinal));
        }

        Assert.DoesNotContain("overlap", Content(files, "CreateMachineHandler.cs"), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("overlap", Content(files, "DeleteBookingHandler.cs"), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("in-memory", "lock (typeof(Booking))")]
    [InlineData("marten", "select 1 from pg_advisory_xact_lock(hashtextextended(?, 0))\", cancellationToken, $\"Booking:{message.MachineId}\");")]
    [InlineData("efcore-sqlserver", "return await dbContext.RunLockedAsync($\"Booking:{message.MachineId}\", async () =>")]
    public void UnderLoad_ProvidersWithoutAConstraint_TakeTurns(string persistence, string expected)
    {
        foreach (var adapter in new[] { "mediator", "wolverine" })
        {
            var files = Generate(adapter, persistence);
            Assert.Contains(expected, Content(files, "CreateBookingHandler.cs"));
            Assert.Contains(expected, Content(files, "UpdateBookingHandler.cs"));
        }
    }

    [Fact]
    public void Marten_TakesTheLockInATransaction_AndLeavesSoftDeletedRowsOut()
    {
        var handler = Content(Generate("wolverine", "marten"), "CreateBookingHandler.cs");
        Assert.True(handler.IndexOf("BeginTransactionAsync", StringComparison.Ordinal) < handler.IndexOf("pg_advisory_xact_lock", StringComparison.Ordinal));
        Assert.Contains("session.Query<Booking>().Where(x => !x.IsDeleted).Where(x => x.MachineId == message.MachineId", handler);
    }

    [Fact]
    public void SqlServer_DbContextRunsTheWorkUnderAnApplicationLock()
    {
        var files = Generate("mediator", "efcore-sqlserver");
        var dbContext = files.Single(f => f.RelativePath.EndsWith("/WorkshopDbContext.cs", StringComparison.Ordinal)).Content;
        Assert.Contains("public Task<T> RunLockedAsync<T>(string key, Func<Task<T>> work, CancellationToken cancellationToken = default) =>", dbContext);
        Assert.Contains("sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction'", dbContext);
        Assert.Contains("Task<T> RunLockedAsync<T>(", Content(files, "IWorkshopDbContext.cs"));
        Assert.Contains("builder.HasIndex(x => new { x.MachineId, x.StartsAt, x.EndsAt }); // noOverlap", Content(files, "BookingConfiguration.cs"));

        // Only when an entity needs it: other solutions' DbContext stays as it was.
        var plain = GenerationRunner.Produce(GenerationTestHarness.ModelFrom(WithoutTheRule(Spec("mediator", "efcore-sqlserver"))));
        Assert.DoesNotContain(plain, f => f.Content.Contains("RunLockedAsync", StringComparison.Ordinal));
    }

    [Fact]
    public void Postgres_DeclaresTheIndexTheConstraintTakesThePlaceOf_AndKeepsItsHandlerPlain()
    {
        var files = Generate("mediator", "efcore-postgres");
        Assert.Contains("builder.HasIndex(x => new { x.MachineId, x.StartsAt, x.EndsAt }).HasDatabaseName(\"EX_Bookings_NoOverlap\");", Content(files, "BookingConfiguration.cs"));
        Assert.DoesNotContain("RunLocked", Content(files, "CreateBookingHandler.cs"));
        Assert.DoesNotContain("lock", Content(files, "CreateBookingHandler.cs"));
    }

    [Theory]
    [InlineData(false, "x.StartsAt < overlapEnd", "message.EndsAt <= message.StartsAt", "EndsAt must be after StartsAt.")]
    [InlineData(true, "x.StartsAt <= overlapEnd", "message.EndsAt < message.StartsAt", "EndsAt must be on or after StartsAt.")]
    public void TheSpecSaysWhetherTheEndIsTaken(bool endTaken, string overlap, string backwards, string message)
    {
        var yaml = endTaken ? Spec("mediator", "in-memory").Replace("per: MachineId }", "per: MachineId, endTaken: true }") : Spec("mediator", "in-memory");
        var handler = Content(GenerationRunner.Produce(GenerationTestHarness.ModelFrom(yaml)), "CreateBookingHandler.cs");
        Assert.Contains(overlap, handler);
        Assert.Contains(backwards, handler);
        Assert.Contains(message, handler);
    }

    [Fact]
    public void ARequiredEnd_AndNoGroup_NeedNoExtras()
    {
        var yaml = Spec("mediator", "in-memory").Replace(", per: MachineId", string.Empty).Replace("EndsAt: DateTimeOffset?", "EndsAt: DateTimeOffset");
        var handler = Content(GenerationRunner.Produce(GenerationTestHarness.ModelFrom(yaml)), "CreateBookingHandler.cs");
        Assert.Contains("if (message.EndsAt <= message.StartsAt)", handler);
        Assert.DoesNotContain("overlapEnd", handler);
        Assert.Contains("FirstOrDefault(x => x.StartsAt < message.EndsAt && message.StartsAt < x.EndsAt)", handler);
        Assert.Contains("already takes {overlapping.StartsAt:O} to {overlapping.EndsAt:O}, which overlaps this one.", handler);
    }

    [Fact]
    public void SurvivesTheModelFile_TheExportedSpec_AndShowsInTheDiff()
    {
        var model = GenerationTestHarness.ModelFrom(Spec("mediator", "in-memory").Replace("per: MachineId }", "per: MachineId, endTaken: true }"));
        var reloaded = ModelSerializer.Deserialize(ModelSerializer.Serialize(model));
        var exported = SpecWriter.Write(SpecExporter.Export(reloaded, "in-memory", "net10.0", "slnx"));
        Assert.Contains("noOverlap: { from: StartsAt, to: EndsAt, per: MachineId, endTaken: true }", exported);
        Assert.True(SpecDiff.Compare(model, GenerationTestHarness.ModelFrom(exported)).IsEmpty);

        var without = GenerationTestHarness.ModelFrom(WithoutTheRule(Spec("mediator", "in-memory")));
        Assert.Contains(SpecDiff.Compare(without, model).Changed, c => c == "entity Bookings.Booking noOverlap: none -> { from: StartsAt, to: EndsAt, per: MachineId, endTaken: true }");
    }

    [Fact]
    public void TheSchemaKnowsTheKey()
    {
        var schema = SpecSchema.Build(SpecApplier.Vocabulary);
        Assert.Contains("\"noOverlap\"", schema);
        Assert.Contains("\"endTaken\"", schema);
    }

    [Theory]
    [InlineData("{ from: StartsAt, to: EndsAt, per: Machine }", "noOverlap.per 'Machine' is not one of Booking's fields")]
    [InlineData("{ from: Note, to: EndsAt }", "noOverlap.from 'Note' is string")]
    [InlineData("{ from: StartsAt, to: StartsAt }", "the same as from")]
    [InlineData("{ from: StartsAt, to: EndsAt, per: Note }", "noOverlap.per 'Note' is string?")]
    public void Mistakes_AreExplained(string rule, string expected)
    {
        var yaml = Spec("mediator", "in-memory").Replace("{ from: StartsAt, to: EndsAt, per: MachineId }", rule).Replace("- EndsAt: DateTimeOffset?", "- EndsAt: DateTimeOffset?\n          - Note: string?");
        var spec = SpecLoader.Load(yaml, SpecApplier.Vocabulary).Spec!;
        Assert.Contains(SpecModelBuilder.Build(spec, PersistenceProvider.InMemory).Errors, e => e.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void AnUnknownKey_IsAnErrorWithItsLine()
    {
        var loaded = SpecLoader.Load(Spec("mediator", "in-memory").Replace("per: MachineId }", "per: MachineId, until: Friday }"), SpecApplier.Vocabulary);
        var error = Assert.Single(loaded.Diagnostics);
        Assert.Contains("until", error.Message);
        Assert.NotNull(error.Line);
    }

    [Fact]
    public void TheMigrationGetsTheConstraint_InPlaceOfTheIndex()
    {
        var model = GenerationTestHarness.ModelFrom(Spec("mediator", "efcore-postgres"));
        const string Migration = """
                    protected override void Up(MigrationBuilder migrationBuilder)
                    {
                        migrationBuilder.CreateIndex(
                            name: "EX_Bookings_NoOverlap",
                            table: "Bookings",
                            columns: new[] { "MachineId", "StartsAt", "EndsAt" });

                        migrationBuilder.CreateIndex(
                            name: "IX_Bookings_Other",
                            table: "Bookings",
                            column: "Other");
                    }

                    protected override void Down(MigrationBuilder migrationBuilder)
                    {
                        migrationBuilder.DropIndex(
                            name: "EX_Bookings_NoOverlap",
                            table: "Bookings");
                    }
            """;

        var result = EfMigrations.ExclusionConstraints(Migration, model);
        Assert.DoesNotContain("name: \"EX_Bookings_NoOverlap\"", result);
        Assert.Contains("name: \"IX_Bookings_Other\"", result);
        Assert.Contains("CREATE EXTENSION IF NOT EXISTS btree_gist;", result);
        Assert.Contains("ALTER TABLE \"Bookings\" ADD CONSTRAINT \"EX_Bookings_NoOverlap\" EXCLUDE USING gist (\"MachineId\" WITH =, %s(\"StartsAt\", \"EndsAt\", ''[)'') WITH &&) WHERE (%s)", result);
        Assert.Contains("RAISE EXCEPTION 'Bookings has rows whose StartsAt to EndsAt periods overlap for the same MachineId", result);
        Assert.Contains("ALTER TABLE \"Bookings\" DROP CONSTRAINT IF EXISTS \"EX_Bookings_NoOverlap\";", result);
        Assert.Equal(Migration, EfMigrations.ExclusionConstraints(Migration.Replace("EX_Bookings_NoOverlap", "IX_Bookings_Plain"), model).Replace("IX_Bookings_Plain", "EX_Bookings_NoOverlap"));
    }

    [Fact]
    public void TakingTheEndChangesTheConstraint()
    {
        var model = GenerationTestHarness.ModelFrom(Spec("mediator", "efcore-postgres").Replace("per: MachineId }", "per: MachineId, endTaken: true }"));
        Assert.Equal("EX_Bookings_NoOverlapEndTaken", NoOverlap.IndexName(model.Features[1].Entities[0]));
        const string Migration = """
                        migrationBuilder.RenameIndex(
                            name: "EX_Bookings_NoOverlap",
                            table: "Bookings",
                            newName: "EX_Bookings_NoOverlapEndTaken");
            """;

        var result = EfMigrations.ExclusionConstraints(Migration, model);
        Assert.Contains("DROP CONSTRAINT IF EXISTS \"EX_Bookings_NoOverlap\";", result);
        Assert.Contains("ADD CONSTRAINT \"EX_Bookings_NoOverlapEndTaken\" EXCLUDE USING gist (\"MachineId\" WITH =, %s(\"StartsAt\", \"EndsAt\", ''[]'') WITH &&)", result);
    }

    private static string WithoutTheRule(string yaml) =>
        string.Join("\n", yaml.Split('\n').Where(l => !l.Contains("noOverlap", StringComparison.Ordinal)));

    private static string Spec(string adapter, string persistence) =>
        Yaml.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence);

    private static string Content(IReadOnlyList<GeneratedFile> files, string name) =>
        files.Single(f => f.RelativePath.EndsWith("/" + name, StringComparison.Ordinal)).Content;

    private static IReadOnlyList<GeneratedFile> Generate(string adapter, string persistence) =>
        GenerationRunner.Produce(GenerationTestHarness.ModelFrom(Spec(adapter, persistence)));
}
