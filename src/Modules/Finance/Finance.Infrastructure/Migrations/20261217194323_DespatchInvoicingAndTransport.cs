using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DespatchInvoicingAndTransport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DeliveryBranchId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InvoiceId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "drivers",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IdNumber = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_drivers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "vehicles",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlateNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vehicles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_despatches_InvoiceId",
                schema: "finance",
                table: "despatches",
                column: "InvoiceId",
                filter: "\"InvoiceId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_drivers_TenantId_CompanyId_Id",
                schema: "finance",
                table: "drivers",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_drivers_TenantId_CompanyId_IdNumber",
                schema: "finance",
                table: "drivers",
                columns: new[] { "TenantId", "CompanyId", "IdNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vehicles_TenantId_CompanyId_Id",
                schema: "finance",
                table: "vehicles",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_vehicles_TenantId_CompanyId_PlateNumber",
                schema: "finance",
                table: "vehicles",
                columns: new[] { "TenantId", "CompanyId", "PlateNumber" },
                unique: true);

            migrationBuilder.EnableCompanyRls("finance", "drivers");
            migrationBuilder.EnableCompanyRls("finance", "vehicles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "drivers",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "vehicles",
                schema: "finance");

            migrationBuilder.DropIndex(
                name: "IX_despatches_InvoiceId",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropColumn(
                name: "DeliveryBranchId",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropColumn(
                name: "InvoiceId",
                schema: "finance",
                table: "despatches");
        }
    }
}
