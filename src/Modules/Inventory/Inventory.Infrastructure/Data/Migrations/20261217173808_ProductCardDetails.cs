using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProductCardDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Price",
                schema: "inventory",
                table: "products",
                newName: "SalesPrice");

            migrationBuilder.AddColumn<string>(
                name: "Brand",
                schema: "inventory",
                table: "products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Currency",
                schema: "inventory",
                table: "products",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Gtip",
                schema: "inventory",
                table: "products",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name2",
                schema: "inventory",
                table: "products",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PriceIncludesVat",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "PurchasePrice",
                schema: "inventory",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PurchaseVatRate",
                schema: "inventory",
                table: "products",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 20m);

            migrationBuilder.AddColumn<decimal>(
                name: "SalesVatRate",
                schema: "inventory",
                table: "products",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 20m);

            migrationBuilder.AddColumn<bool>(
                name: "TrackLot",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "TrackSerial",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "C62");

            migrationBuilder.AddColumn<string>(
                name: "VatExemptionCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WithholdingCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            // Map the old free-text unit to the GİB (UN/ECE Rec 20) code; anything unrecognised becomes C62 (adet).
            migrationBuilder.Sql(
                """
                UPDATE inventory.products SET "UnitCode" = CASE lower(trim(coalesce("Unit", '')))
                    WHEN 'kg' THEN 'KGM' WHEN 'kilo' THEN 'KGM' WHEN 'kilogram' THEN 'KGM'
                    WHEN 'gr' THEN 'GRM' WHEN 'g' THEN 'GRM' WHEN 'gram' THEN 'GRM'
                    WHEN 'lt' THEN 'LTR' WHEN 'l' THEN 'LTR' WHEN 'litre' THEN 'LTR'
                    WHEN 'm' THEN 'MTR' WHEN 'mt' THEN 'MTR' WHEN 'metre' THEN 'MTR'
                    WHEN 'm2' THEN 'MTK' WHEN 'm²' THEN 'MTK' WHEN 'm3' THEN 'MTQ' WHEN 'm³' THEN 'MTQ'
                    WHEN 'ton' THEN 'TNE' WHEN 'paket' THEN 'PA' WHEN 'kutu' THEN 'BX' WHEN 'set' THEN 'SET'
                    WHEN 'saat' THEN 'HUR' WHEN 'gün' THEN 'DAY' WHEN 'ay' THEN 'MON' WHEN 'yıl' THEN 'ANN'
                    ELSE 'C62' END;
                """
            );

            migrationBuilder.DropColumn(
                name: "Unit",
                schema: "inventory",
                table: "products");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "Currency",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "Gtip",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "Name2",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "PriceIncludesVat",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "PurchasePrice",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "PurchaseVatRate",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "SalesVatRate",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "TrackLot",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "TrackSerial",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "VatExemptionCode",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "WithholdingCode",
                schema: "inventory",
                table: "products");

            migrationBuilder.RenameColumn(
                name: "SalesPrice",
                schema: "inventory",
                table: "products",
                newName: "Price");

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                schema: "inventory",
                table: "products",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE inventory.products SET "Unit" = CASE "UnitCode"
                    WHEN 'KGM' THEN 'kg' WHEN 'LTR' THEN 'lt' WHEN 'MTR' THEN 'm' ELSE 'adet' END;
                """
            );

            migrationBuilder.DropColumn(
                name: "UnitCode",
                schema: "inventory",
                table: "products");
        }
    }
}
