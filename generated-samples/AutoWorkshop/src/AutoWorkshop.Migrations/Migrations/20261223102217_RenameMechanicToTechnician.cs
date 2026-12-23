using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoWorkshop.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261223102217_RenameMechanicToTechnician : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ServiceJobs_Mechanics_MechanicId",
            table: "ServiceJobs");

        migrationBuilder.DropPrimaryKey(
            name: "PK_Mechanics",
            table: "Mechanics");

        migrationBuilder.RenameTable(
            name: "Mechanics",
            newName: "Technicians");

        migrationBuilder.AlterColumn<string>(
            name: "FullName",
            table: "Technicians",
            type: "character varying(120)",
            maxLength: 120,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.AddPrimaryKey(
            name: "PK_Technicians",
            table: "Technicians",
            column: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_ServiceJobs_Technicians_MechanicId",
            table: "ServiceJobs",
            column: "MechanicId",
            principalTable: "Technicians",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ServiceJobs_Technicians_MechanicId",
            table: "ServiceJobs");

        migrationBuilder.DropPrimaryKey(
            name: "PK_Technicians",
            table: "Technicians");

        migrationBuilder.RenameTable(
            name: "Technicians",
            newName: "Mechanics");

        migrationBuilder.AlterColumn<string>(
            name: "FullName",
            table: "Mechanics",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(120)",
            oldMaxLength: 120);

        migrationBuilder.AddPrimaryKey(
            name: "PK_Mechanics",
            table: "Mechanics",
            column: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_ServiceJobs_Mechanics_MechanicId",
            table: "ServiceJobs",
            column: "MechanicId",
            principalTable: "Mechanics",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
