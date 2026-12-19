using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StockMovementSources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SourceId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceType",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_ProductId_MovedAt",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "ProductId", "MovedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_TenantId_CompanyId_SourceType_SourceId_Prod~",
                schema: "inventory",
                table: "stock_movements",
                columns: new[] { "TenantId", "CompanyId", "SourceType", "SourceId", "ProductId" },
                unique: true,
                filter: "\"SourceId\" IS NOT NULL");

            // A card's balance is the sum of its movements. Cards created before opening stock became a movement
            // (or whose balance was set by hand) get one opening movement for the difference, dated just before
            // their first movement. Services hold no stock.
            migrationBuilder.Sql("""
                INSERT INTO inventory.stock_movements
                    ("Id", "ProductId", "Quantity", "MovementType", "Notes", "MovedAt", "TenantId", "CompanyId")
                SELECT gen_random_uuid(), p."Id", p."StockQuantity" - COALESCE(m."Total", 0), 6,
                       'Açılış stoğu (hareket kaydı öncesi bakiye)',
                       COALESCE(m."First" - interval '1 second', now()), p."TenantId", p."CompanyId"
                FROM inventory.products p
                LEFT JOIN (
                    SELECT "ProductId", SUM("Quantity") AS "Total", MIN("MovedAt") AS "First"
                    FROM inventory.stock_movements
                    GROUP BY "ProductId"
                ) m ON m."ProductId" = p."Id"
                WHERE p."ProductType" = 0 AND p."StockQuantity" - COALESCE(m."Total", 0) <> 0
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM inventory.stock_movements WHERE \"MovementType\" = 6");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_ProductId_MovedAt",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "IX_stock_movements_TenantId_CompanyId_SourceType_SourceId_Prod~",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "SourceId",
                schema: "inventory",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "SourceType",
                schema: "inventory",
                table: "stock_movements");
        }
    }
}
