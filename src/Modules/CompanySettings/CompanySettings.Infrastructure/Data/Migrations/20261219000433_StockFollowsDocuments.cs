using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CompanySettings.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class StockFollowsDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "StockFollowsDocuments",
                schema: "company_settings",
                table: "company_defaults",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // A company that already works with products or documents keeps stock as it is: documents do not move it
            // until the company turns the setting on. Companies that saved defaults got false from the column;
            // the others, which have data but no row yet, get one. A company with no data takes the new default (on).
            migrationBuilder.Sql("""
                DO $$
                DECLARE source text;
                BEGIN
                    FOREACH source IN ARRAY ARRAY['inventory.products', 'inventory.stock_movements', 'finance.invoices', 'finance.despatches']
                    LOOP
                        IF to_regclass(source) IS NOT NULL THEN
                            EXECUTE format($q$
                                INSERT INTO company_settings.company_defaults
                                    ("Id", "TenantId", "CompanyId", "VatRate", "PriceIncludesVat", "UnitCode", "Currency",
                                     "InvoiceScenario", "SalesDueDays", "StockFollowsDocuments")
                                SELECT DISTINCT ON (s."TenantId", s."CompanyId") gen_random_uuid(), s."TenantId", s."CompanyId",
                                       20, false, 'C62', 0, 1, NULL, false
                                FROM %s s
                                WHERE NOT EXISTS (
                                    SELECT 1 FROM company_settings.company_defaults d
                                    WHERE d."TenantId" = s."TenantId" AND d."CompanyId" = s."CompanyId")
                                $q$, source);
                        END IF;
                    END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StockFollowsDocuments",
                schema: "company_settings",
                table: "company_defaults");
        }
    }
}
