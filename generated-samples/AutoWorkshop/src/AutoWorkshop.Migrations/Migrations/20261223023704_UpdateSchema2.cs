using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoWorkshop.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261223023704_UpdateSchema2 : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Model",
            table: "Vehicles");

        migrationBuilder.RenameColumn(
            name: "Phone",
            table: "Customers",
            newName: "MobileNumber");

        migrationBuilder.AddColumn<Guid>(
            name: "MechanicId",
            table: "ServiceJobs",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Mechanics",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FullName = table.Column<string>(type: "text", nullable: false),
                HourlyRateCents = table.Column<long>(type: "bigint", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true),
                CorrelationId = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Mechanics", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ServiceJobs_BookedFor",
            table: "ServiceJobs",
            column: "BookedFor");

        migrationBuilder.CreateIndex(
            name: "IX_ServiceJobs_MechanicId",
            table: "ServiceJobs",
            column: "MechanicId");

        migrationBuilder.AddForeignKey(
            name: "FK_ServiceJobs_Mechanics_MechanicId",
            table: "ServiceJobs",
            column: "MechanicId",
            principalTable: "Mechanics",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ServiceJobs_Mechanics_MechanicId",
            table: "ServiceJobs");

        migrationBuilder.DropTable(
            name: "Mechanics");

        migrationBuilder.DropIndex(
            name: "IX_ServiceJobs_BookedFor",
            table: "ServiceJobs");

        migrationBuilder.DropIndex(
            name: "IX_ServiceJobs_MechanicId",
            table: "ServiceJobs");

        migrationBuilder.DropColumn(
            name: "MechanicId",
            table: "ServiceJobs");

        migrationBuilder.RenameColumn(
            name: "MobileNumber",
            table: "Customers",
            newName: "Phone");

        migrationBuilder.AddColumn<string>(
            name: "Model",
            table: "Vehicles",
            type: "text",
            nullable: false,
            defaultValue: "");
    }
}
