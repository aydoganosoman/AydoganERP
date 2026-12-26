using System;
using System.Collections.Generic;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCommercialReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOfficial",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "commercial_receipt_sequences",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    LastValue = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_receipt_sequences", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "commercial_receipts",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptNumber = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ExternalDocumentNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ReceiptType = table.Column<short>(type: "smallint", nullable: false),
                    Channel = table.Column<short>(type: "smallint", nullable: false),
                    Status = table.Column<short>(type: "smallint", nullable: false),
                    PriceMode = table.Column<short>(type: "smallint", nullable: false),
                    ReceiptDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IssueTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    DueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    ReceiptDiscountRate = table.Column<decimal>(type: "numeric(9,4)", nullable: true),
                    ReceiptDiscountAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    RoundingAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    SubTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DiscountTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    VatTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    PayableTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    PaidAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    PaymentStatus = table.Column<short>(type: "smallint", nullable: false),
                    ConvertedInvoiceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConvertedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReferenceReceiptId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    FolderId = table.Column<Guid>(type: "uuid", nullable: true),
                    TagIds = table.Column<List<Guid>>(type: "uuid[]", nullable: false),
                    PostedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_receipts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "commercial_receipt_lines",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Barcode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    DiscountRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    Note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    GrossAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ReceiptDiscountShare = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    NetAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    VatAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    LineTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Discounts = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_receipt_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_commercial_receipt_lines_commercial_receipts_ReceiptId",
                        column: x => x.ReceiptId,
                        principalSchema: "finance",
                        principalTable: "commercial_receipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "commercial_receipt_payments",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceiptId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentChannel = table.Column<short>(type: "smallint", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    TenderedAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    ChangeAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    PaidAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcquirerId = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    InstallmentCount = table.Column<int>(type: "integer", nullable: true),
                    ApprovalCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ExternalReference = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commercial_receipt_payments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_commercial_receipt_payments_commercial_receipts_ReceiptId",
                        column: x => x.ReceiptId,
                        principalSchema: "finance",
                        principalTable: "commercial_receipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_CustomerId_Curr~1",
                schema: "finance",
                table: "customer_ledger_entries",
                columns: new[] { "TenantId", "CompanyId", "CustomerId", "Currency", "IsOfficial", "EntryDate" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_lines_ReceiptId",
                schema: "finance",
                table: "commercial_receipt_lines",
                column: "ReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_lines_TenantId_CompanyId_Id",
                schema: "finance",
                table: "commercial_receipt_lines",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_lines_TenantId_CompanyId_ReceiptId_LineN~",
                schema: "finance",
                table: "commercial_receipt_lines",
                columns: new[] { "TenantId", "CompanyId", "ReceiptId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_payments_ReceiptId",
                schema: "finance",
                table: "commercial_receipt_payments",
                column: "ReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_payments_TenantId_CompanyId_Id",
                schema: "finance",
                table: "commercial_receipt_payments",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_payments_TenantId_CompanyId_ReceiptId",
                schema: "finance",
                table: "commercial_receipt_payments",
                columns: new[] { "TenantId", "CompanyId", "ReceiptId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_payments_TenantId_CompanyId_TransactionId",
                schema: "finance",
                table: "commercial_receipt_payments",
                columns: new[] { "TenantId", "CompanyId", "TransactionId" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_sequences_TenantId_CompanyId_Id",
                schema: "finance",
                table: "commercial_receipt_sequences",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipt_sequences_TenantId_CompanyId_Prefix_Year",
                schema: "finance",
                table: "commercial_receipt_sequences",
                columns: new[] { "TenantId", "CompanyId", "Prefix", "Year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_CategoryId",
                schema: "finance",
                table: "commercial_receipts",
                column: "CategoryId",
                filter: "\"CategoryId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_FolderId",
                schema: "finance",
                table: "commercial_receipts",
                column: "FolderId",
                filter: "\"FolderId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TagIds",
                schema: "finance",
                table: "commercial_receipts",
                column: "TagIds")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_ConvertedInvoiceId",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "ConvertedInvoiceId" },
                filter: "\"ConvertedInvoiceId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_CustomerId",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "CustomerId" },
                filter: "\"CustomerId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_Id",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_ReceiptDate",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "ReceiptDate" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_ReceiptNumber",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "ReceiptNumber" },
                unique: true,
                filter: "\"ReceiptNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_ReceiptType_Channel_~",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "ReceiptType", "Channel", "Status" });

            migrationBuilder.EnableCompanyRls("finance", "commercial_receipts");
            migrationBuilder.EnableCompanyRls("finance", "commercial_receipt_lines");
            migrationBuilder.EnableCompanyRls("finance", "commercial_receipt_payments");
            migrationBuilder.EnableCompanyRls("finance", "commercial_receipt_sequences");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "commercial_receipt_lines",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "commercial_receipt_payments",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "commercial_receipt_sequences",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "commercial_receipts",
                schema: "finance");

            migrationBuilder.DropIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_CustomerId_Curr~1",
                schema: "finance",
                table: "customer_ledger_entries");

            migrationBuilder.DropColumn(
                name: "IsOfficial",
                schema: "finance",
                table: "customer_ledger_entries");
        }
    }
}
