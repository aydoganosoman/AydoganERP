using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductOriginCountry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OriginCountryCode",
                schema: "inventory",
                table: "products",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true,
                comment: "Ürünün menşei ülke ISO 3166-1 alpha-2 kodu (system.countries.Code referansı; hizmetlerde NULL).");

            migrationBuilder.AddColumn<string>(
                name: "OriginCountryName",
                schema: "inventory",
                table: "products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Ürünün menşei ülke Türkçe adı anlık kopyası (hizmetlerde NULL).");

            migrationBuilder.CreateIndex(
                name: "IX_products_CompanyId_OriginCountryCode",
                schema: "inventory",
                table: "products",
                columns: new[] { "CompanyId", "OriginCountryCode" });

            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM information_schema.tables
                        WHERE table_schema = 'system' AND table_name = 'gs1_country_prefixes'
                    ) AND EXISTS (
                        SELECT 1
                        FROM information_schema.tables
                        WHERE table_schema = 'system' AND table_name = 'countries'
                    ) THEN
                        WITH cleaned_barcodes AS (
                            SELECT
                                b."ProductId",
                                b."IsPrimary",
                                b."Id",
                                regexp_replace(b."Value", '[\s-]+', '', 'g') AS digits
                            FROM inventory.product_barcodes b
                            INNER JOIN inventory.products p ON p."Id" = b."ProductId"
                            WHERE p."OriginCountryCode" IS NULL
                              AND p."ProductType" <> 1
                        ),
                        prefixes AS (
                            SELECT
                                cb."ProductId",
                                cb."IsPrimary",
                                cb."Id",
                                CASE
                                    WHEN cb.digits ~ '^[0-9]{13}$' OR cb.digits ~ '^[0-9]{8}$'
                                        THEN left(cb.digits, 3)::int
                                    WHEN cb.digits ~ '^[0-9]{12}$'
                                        THEN ('0' || left(cb.digits, 2))::int
                                    WHEN cb.digits ~ '^[0-9]{14}$'
                                        THEN substring(cb.digits, 2, 3)::int
                                    ELSE NULL
                                END AS prefix
                            FROM cleaned_barcodes cb
                        ),
                        best_match AS (
                            SELECT DISTINCT ON (pr."ProductId")
                                pr."ProductId",
                                c."Code" AS "CountryCode",
                                c."NameTr" AS "CountryName"
                            FROM prefixes pr
                            INNER JOIN system.gs1_country_prefixes gp
                                ON pr.prefix IS NOT NULL
                               AND pr.prefix BETWEEN gp."PrefixStart" AND gp."PrefixEnd"
                            INNER JOIN system.countries c
                                ON c."Code" = gp."CountryCode"
                            ORDER BY pr."ProductId", pr."IsPrimary" DESC, pr."Id" ASC
                        )
                        UPDATE inventory.products p
                        SET
                            "OriginCountryCode" = bm."CountryCode",
                            "OriginCountryName" = bm."CountryName"
                        FROM best_match bm
                        WHERE p."Id" = bm."ProductId"
                          AND p."OriginCountryCode" IS NULL
                          AND p."ProductType" <> 1;
                    END IF;
                END $$;
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_products_CompanyId_OriginCountryCode",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "OriginCountryCode",
                schema: "inventory",
                table: "products");

            migrationBuilder.DropColumn(
                name: "OriginCountryName",
                schema: "inventory",
                table: "products");
        }
    }
}
