using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoWorkshop.Migrations.Migrations;

/// <inheritdoc />
public partial class _20261223023640_UpdateSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<short>(
            name: "Year",
            table: "Vehicles",
            type: "smallint",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AddColumn<int>(
            name: "Mileage",
            table: "Vehicles",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "Vin",
            table: "Vehicles",
            type: "text",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AlterColumn<string>(
            name: "Phone",
            table: "Customers",
            type: "text",
            nullable: false,
            defaultValue: "",
            oldClrType: typeof(string),
            oldType: "text",
            oldNullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PreferredContact",
            table: "Customers",
            type: "text",
            nullable: false,
            defaultValue: "Email");

        migrationBuilder.CreateTable(
            name: "Parts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Sku = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Name = table.Column<string>(type: "text", nullable: false),
                PriceCents = table.Column<long>(type: "bigint", nullable: false),
                StockQuantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true),
                CorrelationId = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Parts", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "JobParts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ServiceJobId = table.Column<Guid>(type: "uuid", nullable: false),
                PartId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                UnitPriceCents = table.Column<long>(type: "bigint", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedBy = table.Column<string>(type: "text", nullable: true),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                UpdatedBy = table.Column<string>(type: "text", nullable: true),
                CorrelationId = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobParts", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobParts_Parts_PartId",
                    column: x => x.PartId,
                    principalTable: "Parts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_JobParts_ServiceJobs_ServiceJobId",
                    column: x => x.ServiceJobId,
                    principalTable: "ServiceJobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_JobParts_PartId",
            table: "JobParts",
            column: "PartId");

        migrationBuilder.CreateIndex(
            name: "IX_JobParts_ServiceJobId",
            table: "JobParts",
            column: "ServiceJobId");

        migrationBuilder.CreateIndex(
            name: "IX_Parts_Sku",
            table: "Parts",
            column: "Sku",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "JobParts");

        migrationBuilder.DropTable(
            name: "Parts");

        migrationBuilder.DropColumn(
            name: "Mileage",
            table: "Vehicles");

        migrationBuilder.DropColumn(
            name: "Vin",
            table: "Vehicles");

        migrationBuilder.DropColumn(
            name: "PreferredContact",
            table: "Customers");

        migrationBuilder.AlterColumn<int>(
            name: "Year",
            table: "Vehicles",
            type: "integer",
            nullable: false,
            oldClrType: typeof(short),
            oldType: "smallint");

        migrationBuilder.AlterColumn<string>(
            name: "Phone",
            table: "Customers",
            type: "text",
            nullable: true,
            oldClrType: typeof(string),
            oldType: "text");
    }
}
