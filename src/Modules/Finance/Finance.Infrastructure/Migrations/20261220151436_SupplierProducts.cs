using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SupplierProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "supplier_products",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierTaxNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SupplierKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_supplier_products", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_supplier_products_TenantId_CompanyId_Id",
                schema: "finance",
                table: "supplier_products",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_supplier_products_TenantId_CompanyId_SupplierTaxNumber_Supp~",
                schema: "finance",
                table: "supplier_products",
                columns: new[] { "TenantId", "CompanyId", "SupplierTaxNumber", "SupplierKey" },
                unique: true);

            migrationBuilder.EnableCompanyRls("finance", "supplier_products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "supplier_products",
                schema: "finance");
        }
    }
}
