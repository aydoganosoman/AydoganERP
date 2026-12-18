using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductUnitsAndBarcodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "product_units",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Multiplier = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    SalesPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PurchasePrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_units", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_units_products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "inventory",
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_barcodes",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    Value = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Symbology = table.Column<int>(type: "integer", nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_barcodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_product_barcodes_product_units_ProductUnitId",
                        column: x => x.ProductUnitId,
                        principalSchema: "inventory",
                        principalTable: "product_units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_barcodes_products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "inventory",
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_ProductId",
                schema: "inventory",
                table: "product_barcodes",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_ProductUnitId",
                schema: "inventory",
                table: "product_barcodes",
                column: "ProductUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "product_barcodes",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_TenantId_CompanyId_Value",
                schema: "inventory",
                table: "product_barcodes",
                columns: new[] { "TenantId", "CompanyId", "Value" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_units_ProductId_UnitCode",
                schema: "inventory",
                table: "product_units",
                columns: new[] { "ProductId", "UnitCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_units_TenantId_CompanyId_Id",
                schema: "inventory",
                table: "product_units",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            // Each product's single barcode becomes the primary barcode of its base unit (symbology Other: the kind is not known).
            migrationBuilder.Sql("""
                INSERT INTO "inventory"."product_barcodes" ("Id", "TenantId", "CompanyId", "ProductId", "ProductUnitId", "Value", "Symbology", "IsPrimary")
                SELECT gen_random_uuid(), "TenantId", "CompanyId", "Id", NULL, "Barcode", 0, TRUE
                FROM "inventory"."products"
                WHERE "Barcode" IS NOT NULL;
                """);

            migrationBuilder.DropIndex(
                name: "IX_products_TenantId_CompanyId_Barcode",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "Barcode",
                schema: "inventory",
                table: "products");

            migrationBuilder.EnableCompanyRls("inventory", "product_units");
            migrationBuilder.EnableCompanyRls("inventory", "product_barcodes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Barcode",
                schema: "inventory",
                table: "products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            // Back to one barcode per product: the base unit's primary one.
            migrationBuilder.Sql("""
                UPDATE "inventory"."products" AS p
                SET "Barcode" = b."Value"
                FROM "inventory"."product_barcodes" AS b
                WHERE b."ProductId" = p."Id" AND b."ProductUnitId" IS NULL AND b."IsPrimary";
                """);

            migrationBuilder.DropTable(
                name: "product_barcodes",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "product_units",
                schema: "inventory");

            migrationBuilder.CreateIndex(
                name: "IX_products_TenantId_CompanyId_Barcode",
                schema: "inventory",
                table: "products",
                columns: new[] { "TenantId", "CompanyId", "Barcode" },
                unique: true,
                filter: "\"Barcode\" IS NOT NULL");
        }
    }
}
