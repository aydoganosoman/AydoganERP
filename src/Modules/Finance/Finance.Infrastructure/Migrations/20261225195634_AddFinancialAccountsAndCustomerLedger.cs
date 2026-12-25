using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFinancialAccountsAndCustomerLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customer_balances",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    DebitTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CreditTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Balance = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_balances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "customer_ledger_entries",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Direction = table.Column<short>(type: "smallint", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    TryAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    SourceType = table.Column<short>(type: "smallint", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReversalOfId = table.Column<Guid>(type: "uuid", nullable: true),
                    DocumentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_ledger_entries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "financial_accounts",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    AccountType = table.Column<int>(type: "integer", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CurrentBalance = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CompanyBankAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    BankCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    AcquirerId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    TerminalSlotIndex = table.Column<int>(type: "integer", nullable: true),
                    SettlementAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    CommissionRate = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    SettlementDays = table.Column<int>(type: "integer", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_accounts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_customer_balances_TenantId_CompanyId_CustomerId_Currency",
                schema: "finance",
                table: "customer_balances",
                columns: new[] { "TenantId", "CompanyId", "CustomerId", "Currency" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_balances_TenantId_CompanyId_Id",
                schema: "finance",
                table: "customer_balances",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_CustomerId_Curre~",
                schema: "finance",
                table: "customer_ledger_entries",
                columns: new[] { "TenantId", "CompanyId", "CustomerId", "Currency", "EntryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_Id",
                schema: "finance",
                table: "customer_ledger_entries",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_SourceType_Sourc~",
                schema: "finance",
                table: "customer_ledger_entries",
                columns: new[] { "TenantId", "CompanyId", "SourceType", "SourceId" },
                unique: true,
                filter: "\"SourceId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_AccountType_IsActive",
                schema: "finance",
                table: "financial_accounts",
                columns: new[] { "TenantId", "CompanyId", "AccountType", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_Code",
                schema: "finance",
                table: "financial_accounts",
                columns: new[] { "TenantId", "CompanyId", "Code" },
                unique: true,
                filter: "\"Code\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_Id",
                schema: "finance",
                table: "financial_accounts",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            // Backfill existing issued invoices into the append-only customer ledger and materialized balances.
            migrationBuilder.Sql("""
                INSERT INTO finance.customer_ledger_entries (
                    "Id", "TenantId", "CompanyId", "CustomerId", "EntryDate",
                    "Direction", "Amount", "Currency", "ExchangeRate", "TryAmount",
                    "SourceType", "SourceId", "ReversalOfId", "DocumentNumber", "Description", "CreatedAtUtc"
                )
                SELECT
                    gen_random_uuid(),
                    i."TenantId",
                    i."CompanyId",
                    i."CustomerId",
                    i."InvoiceDate",
                    CASE WHEN i."InvoiceType" = 0 THEN 1 ELSE 2 END,
                    ROUND(i."PayableTotal", 2),
                    i."Currency",
                    i."ExchangeRate",
                    CASE WHEN UPPER(i."Currency") = 'TRY'
                        THEN ROUND(i."PayableTotal", 2)
                        ELSE ROUND(i."PayableTotal" * i."ExchangeRate", 2)
                    END,
                    2,
                    i."Id",
                    NULL,
                    i."DocumentNumber",
                    CASE
                        WHEN i."InvoiceType" = 0 AND i."Kind" = 2 THEN 'Alıştan İade Faturası'
                        WHEN i."InvoiceType" = 1 AND i."Kind" = 2 THEN 'Satıştan İade Faturası'
                        WHEN i."InvoiceType" = 0 THEN 'Satış Faturası'
                        ELSE 'Alış Faturası'
                    END || CASE WHEN i."DocumentNumber" IS NOT NULL THEN ' ' || i."DocumentNumber" ELSE '' END,
                    NOW()
                FROM finance.invoices i
                WHERE i."Status" = 1
                  AND i."CustomerId" IS NOT NULL
                  AND i."PayableTotal" > 0
                ON CONFLICT ("TenantId", "CompanyId", "SourceType", "SourceId") WHERE "SourceId" IS NOT NULL DO NOTHING;

                INSERT INTO finance.customer_balances (
                    "Id", "TenantId", "CompanyId", "CustomerId", "Currency",
                    "DebitTotal", "CreditTotal", "Balance", "UpdatedAtUtc"
                )
                SELECT
                    gen_random_uuid(),
                    e."TenantId",
                    e."CompanyId",
                    e."CustomerId",
                    e."Currency",
                    SUM(CASE WHEN e."Direction" = 1 THEN e."Amount" ELSE 0 END),
                    SUM(CASE WHEN e."Direction" = 2 THEN e."Amount" ELSE 0 END),
                    SUM(CASE WHEN e."Direction" = 1 THEN e."Amount" ELSE -e."Amount" END),
                    NOW()
                FROM finance.customer_ledger_entries e
                GROUP BY e."TenantId", e."CompanyId", e."CustomerId", e."Currency"
                ON CONFLICT ("TenantId", "CompanyId", "CustomerId", "Currency") DO NOTHING;
                """);

            migrationBuilder.EnableCompanyRls("finance", "financial_accounts");
            migrationBuilder.EnableCompanyRls("finance", "customer_ledger_entries");
            migrationBuilder.EnableCompanyRls("finance", "customer_balances");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer_balances",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "customer_ledger_entries",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "financial_accounts",
                schema: "finance");
        }
    }
}
