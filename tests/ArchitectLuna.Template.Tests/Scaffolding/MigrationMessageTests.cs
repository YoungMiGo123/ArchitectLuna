using ArchitectLuna.Cli.Scaffolding;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>docs/plans/017, gaps 2 and 11: a migration that couldn't be added is remembered, and its reason is readable.</summary>
public sealed class MigrationMessageTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("luna-pending-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void ErrorsOnly_KeepsTheCommandAndEachErrorOnce()
    {
        const string log = """
            'dotnet build src/Shop.Migrations/Shop.Migrations.csproj --no-restore -v quiet' failed with exit code 1.
            /x/src/Shop.Infrastructure/Shop.Infrastructure.csproj : warning NU1510: PackageReference will not be pruned.
            /x/src/Shop.Application/Handler.cs(33,30): error CS7036: There is no argument given that corresponds to 'Mileage' [/x/src/Shop.Application/Shop.Application.csproj]

            Build FAILED.

            /x/src/Shop.Infrastructure/Shop.Infrastructure.csproj : warning NU1510: PackageReference will not be pruned.
            /x/src/Shop.Application/Handler.cs(33,30): error CS7036: There is no argument given that corresponds to 'Mileage' [/x/src/Shop.Application/Shop.Application.csproj]
                3 Warning(s)
                1 Error(s)
            """;

        Assert.Equal(
            "'dotnet build src/Shop.Migrations/Shop.Migrations.csproj --no-restore -v quiet' failed with exit code 1.\n"
            + "/x/src/Shop.Application/Handler.cs(33,30): error CS7036: There is no argument given that corresponds to 'Mileage'",
            EfMigrations.ErrorsOnly(log));
    }

    [Fact]
    public void ErrorsOnly_LeavesOtherFailuresAsTheyAre() =>
        Assert.Equal("dotnet-ef was not found.", EfMigrations.ErrorsOnly("dotnet-ef was not found.\n"));

    [Fact]
    public void Pending_ReadsTheMarker()
    {
        Assert.Null(EfMigrations.Pending(_root));
        Directory.CreateDirectory(Path.Combine(_root, ".architect"));
        File.WriteAllText(EfMigrations.PendingMarker(_root), "AddPart\n");
        Assert.Equal("AddPart", EfMigrations.Pending(_root));
    }
}
