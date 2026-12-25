using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Customers.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class CurrencyCodeToIsoString : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE customers.customer_bank_accounts
                    ALTER COLUMN "CurrencyType" DROP DEFAULT,
                    ALTER COLUMN "CurrencyType" TYPE character varying(3)
                    USING CASE "CurrencyType" WHEN 0 THEN 'TRY' WHEN 1 THEN 'USD' WHEN 2 THEN 'EUR' WHEN 3 THEN 'GBP' ELSE 'TRY' END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE customers.customer_bank_accounts
                    ALTER COLUMN "CurrencyType" DROP DEFAULT,
                    ALTER COLUMN "CurrencyType" TYPE integer
                    USING CASE "CurrencyType" WHEN 'TRY' THEN 0 WHEN 'USD' THEN 1 WHEN 'EUR' THEN 2 WHEN 'GBP' THEN 3 ELSE 0 END;
                """);
        }
    }
}
