using System;
using System.Collections.Generic;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFinancialTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "account_movements",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    MovementDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Direction = table.Column<short>(type: "smallint", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    TryAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ReversalOfMovementId = table.Column<Guid>(type: "uuid", nullable: true),
                    DocumentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_movements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "financial_transactions",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionType = table.Column<short>(type: "smallint", nullable: false),
                    PaymentChannel = table.Column<short>(type: "smallint", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CounterAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    TryAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CounterAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    CounterCurrency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    CounterExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    DocumentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AcquirerId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    InstallmentCount = table.Column<int>(type: "integer", nullable: true),
                    ApprovalCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ExternalReference = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    IsReversed = table.Column<bool>(type: "boolean", nullable: false),
                    ReversedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReversalTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReversalOfTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    FolderId = table.Column<Guid>(type: "uuid", nullable: true),
                    TagIds = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_transactions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_account_movements_TenantId_CompanyId_AccountId_MovementDate",
                schema: "finance",
                table: "account_movements",
                columns: new[] { "TenantId", "CompanyId", "AccountId", "MovementDate" });

            migrationBuilder.CreateIndex(
                name: "IX_account_movements_TenantId_CompanyId_Id",
                schema: "finance",
                table: "account_movements",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_account_movements_TenantId_CompanyId_TransactionId",
                schema: "finance",
                table: "account_movements",
                columns: new[] { "TenantId", "CompanyId", "TransactionId" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_TagIds",
                schema: "finance",
                table: "financial_transactions",
                column: "TagIds")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_AccountId_Transac~",
                schema: "finance",
                table: "financial_transactions",
                columns: new[] { "TenantId", "CompanyId", "AccountId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_CustomerId_Transa~",
                schema: "finance",
                table: "financial_transactions",
                columns: new[] { "TenantId", "CompanyId", "CustomerId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_Id",
                schema: "finance",
                table: "financial_transactions",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_TransactionDate",
                schema: "finance",
                table: "financial_transactions",
                columns: new[] { "TenantId", "CompanyId", "TransactionDate" });

            migrationBuilder.EnableCompanyRls("finance", "financial_transactions");
            migrationBuilder.EnableCompanyRls("finance", "account_movements");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_movements",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "financial_transactions",
                schema: "finance");
        }
    }
}
