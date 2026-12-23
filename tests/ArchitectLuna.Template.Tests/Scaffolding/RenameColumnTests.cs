using ArchitectLuna.Cli.Scaffolding;
using Xunit;

namespace ArchitectLuna.Template.Tests.Scaffolding;

/// <summary>docs/plans/017, gap 3: a field renamed with renamedFrom keeps its column and data.</summary>
public sealed class RenameColumnTests
{
    private const string Migration = """
        public partial class UpdateSchema : Migration
        {
            /// <inheritdoc />
            protected override void Up(MigrationBuilder migrationBuilder)
            {
                migrationBuilder.DropIndex(
                    name: "IX_Customers_Phone",
                    table: "Customers");

                migrationBuilder.DropColumn(
                    name: "Phone",
                    table: "Customers");

                migrationBuilder.DropColumn(
                    name: "Model",
                    table: "Vehicles");

                migrationBuilder.AddColumn<string>(
                    name: "MobileNumber",
                    table: "Customers",
                    type: "text",
                    nullable: false,
                    defaultValue: "");

                migrationBuilder.CreateIndex(
                    name: "IX_Customers_MobileNumber",
                    table: "Customers",
                    column: "MobileNumber",
                    unique: true);
            }

            /// <inheritdoc />
            protected override void Down(MigrationBuilder migrationBuilder)
            {
                migrationBuilder.DropColumn(
                    name: "MobileNumber",
                    table: "Customers");

                migrationBuilder.AddColumn<string>(
                    name: "Model",
                    table: "Vehicles",
                    type: "text",
                    nullable: false,
                    defaultValue: "");

                migrationBuilder.AddColumn<string>(
                    name: "Phone",
                    table: "Customers",
                    type: "text",
                    nullable: false,
                    defaultValue: "a;b \"quoted\"");
            }
        }
        """;

    [Fact]
    public void DropAndAdd_BecomeOneRename_BothWays()
    {
        var result = EfMigrations.RenameColumns(Migration, [("Phone", "MobileNumber")]);
        var (up, down) = (result.Split("protected override void Down")[0], result.Split("protected override void Down")[1]);

        Assert.Contains("""
                    migrationBuilder.RenameColumn(
                        name: "Phone",
                        table: "Customers",
                        newName: "MobileNumber");
            """, up);
        Assert.DoesNotContain("name: \"MobileNumber\",\n            table: \"Customers\",\n            type:", up);
        Assert.DoesNotContain("DropColumn(\n            name: \"Phone\"", up);
        Assert.Contains("name: \"Model\"", up); // a real removal stays
        Assert.Contains("CreateIndex", up);

        Assert.Contains("""
                    migrationBuilder.RenameColumn(
                        name: "MobileNumber",
                        table: "Customers",
                        newName: "Phone");
            """, down);
        Assert.DoesNotContain("a;b", down);
        Assert.Contains("name: \"Model\",\n            table: \"Vehicles\"", down);
    }

    [Fact]
    public void NoPair_NoChange()
    {
        Assert.Equal(Migration, EfMigrations.RenameColumns(Migration, [("Email", "EmailAddress")]));
        Assert.Equal(Migration, EfMigrations.RenameColumns(Migration, [("Phone", "Mobile")]));
    }
}
