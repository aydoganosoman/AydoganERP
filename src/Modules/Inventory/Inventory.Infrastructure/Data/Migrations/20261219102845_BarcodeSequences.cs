using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class BarcodeSequences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "barcode_sequences",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Symbology = table.Column<int>(type: "integer", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LastValue = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_barcode_sequences", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_barcode_sequences_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "barcode_sequences",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_barcode_sequences_TenantId_CompanyId_Symbology_Prefix",
                schema: "inventory",
                table: "barcode_sequences",
                columns: new[] { "TenantId", "CompanyId", "Symbology", "Prefix" },
                unique: true);

            migrationBuilder.EnableCompanyRls("inventory", "barcode_sequences");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "barcode_sequences",
                schema: "inventory");
        }
    }
}
