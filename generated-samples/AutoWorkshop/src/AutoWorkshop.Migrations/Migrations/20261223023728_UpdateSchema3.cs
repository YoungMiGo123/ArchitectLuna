using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoWorkshop.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261223023728_UpdateSchema3 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Colour",
            table: "Vehicles",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Notes",
            table: "ServiceJobs",
            type: "text",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Colour",
            table: "Vehicles");

        migrationBuilder.DropColumn(
            name: "Notes",
            table: "ServiceJobs");
    }
}
