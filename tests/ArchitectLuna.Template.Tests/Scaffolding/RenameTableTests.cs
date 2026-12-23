using ArchitectLuna.Cli.Scaffolding;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>
/// docs/plans/017, gap 13 (story 9.10): the model snapshot learns an entity's new name before the migration is
/// added, so EF Core renames the table instead of dropping it with its rows.
/// </summary>
public sealed class RenameTableTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("architect-luna-snapshot").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const string Snapshot = """
        modelBuilder.Entity("Shop.Domain.Entities.Customer", b =>
            {
                b.Property<Guid>("Id");
                b.ToTable("Customers");
            });

        modelBuilder.Entity("Shop.Domain.Entities.CustomerNote", b => { b.ToTable("CustomerNotes"); });

        modelBuilder.Entity("Shop.Domain.Entities.Vehicle", b =>
            {
                b.HasOne("Shop.Domain.Entities.Customer", null)
                    .WithMany()
                    .HasForeignKey("CustomerId");
            });
        """;

    private string Write()
    {
        var path = Path.Combine(_folder, "ShopDbContextModelSnapshot.cs");
        File.WriteAllText(path, Snapshot);
        return path;
    }

    [Fact]
    public void RenamesTheEntity_KeepsTheTable()
    {
        var path = Write();

        var done = EfMigrations.RenameEntitiesInSnapshot(_folder, "Shop.Domain.Entities", new[] { ("Customer", "Client") });

        Assert.Equal(new[] { ("Customer", "Client") }, done);
        var code = File.ReadAllText(path);
        Assert.Contains("modelBuilder.Entity(\"Shop.Domain.Entities.Client\", b =>", code);
        Assert.Contains("b.HasOne(\"Shop.Domain.Entities.Client\", null)", code);
        Assert.Contains("b.ToTable(\"Customers\");", code); // what the database has, until the migration renames it
        Assert.Contains("\"Shop.Domain.Entities.CustomerNote\"", code);
        Assert.DoesNotContain("\"Shop.Domain.Entities.Customer\"", code);
    }

    [Fact]
    public void OnceDone_ItIsDone()
    {
        Write();
        EfMigrations.RenameEntitiesInSnapshot(_folder, "Shop.Domain.Entities", new[] { ("Customer", "Client") });

        Assert.Empty(EfMigrations.RenameEntitiesInSnapshot(_folder, "Shop.Domain.Entities", new[] { ("Customer", "Client") }));
    }

    [Fact]
    public void NoSnapshot_NothingToDo() =>
        Assert.Empty(EfMigrations.RenameEntitiesInSnapshot(Path.Combine(_folder, "missing"), "Shop.Domain.Entities", new[] { ("Customer", "Client") }));
}
