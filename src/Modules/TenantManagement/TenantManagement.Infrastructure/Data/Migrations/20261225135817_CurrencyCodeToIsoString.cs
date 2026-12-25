using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TenantManagement.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CurrencyCodeToIsoString : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE master.tenant_billing_records
                    ALTER COLUMN "Currency" DROP DEFAULT,
                    ALTER COLUMN "Currency" TYPE character varying(3)
                    USING CASE "Currency" WHEN 0 THEN 'TRY' WHEN 1 THEN 'USD' WHEN 2 THEN 'EUR' WHEN 3 THEN 'GBP' ELSE 'TRY' END;

                ALTER TABLE master.tenant_billing_profiles
                    ALTER COLUMN "BillingCurrency" DROP DEFAULT,
                    ALTER COLUMN "BillingCurrency" TYPE character varying(3)
                    USING CASE "BillingCurrency" WHEN 0 THEN 'TRY' WHEN 1 THEN 'USD' WHEN 2 THEN 'EUR' WHEN 3 THEN 'GBP' ELSE 'TRY' END;

                ALTER TABLE master.companies
                    ALTER COLUMN "Currency" DROP DEFAULT,
                    ALTER COLUMN "Currency" TYPE character varying(3)
                    USING CASE "Currency" WHEN 0 THEN 'TRY' WHEN 1 THEN 'USD' WHEN 2 THEN 'EUR' WHEN 3 THEN 'GBP' ELSE 'TRY' END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE master.tenant_billing_records
                    ALTER COLUMN "Currency" DROP DEFAULT,
                    ALTER COLUMN "Currency" TYPE integer
                    USING CASE "Currency" WHEN 'TRY' THEN 0 WHEN 'USD' THEN 1 WHEN 'EUR' THEN 2 WHEN 'GBP' THEN 3 ELSE 0 END;

                ALTER TABLE master.tenant_billing_profiles
                    ALTER COLUMN "BillingCurrency" DROP DEFAULT,
                    ALTER COLUMN "BillingCurrency" TYPE integer
                    USING CASE "BillingCurrency" WHEN 'TRY' THEN 0 WHEN 'USD' THEN 1 WHEN 'EUR' THEN 2 WHEN 'GBP' THEN 3 ELSE 0 END;

                ALTER TABLE master.companies
                    ALTER COLUMN "Currency" DROP DEFAULT,
                    ALTER COLUMN "Currency" TYPE integer
                    USING CASE "Currency" WHEN 'TRY' THEN 0 WHEN 'USD' THEN 1 WHEN 'EUR' THEN 2 WHEN 'GBP' THEN 3 ELSE 0 END;
                """);
        }
    }
}
