using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EInvoice.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IncomingDespatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DespatchError",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DespatchesSyncedUntil",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "incoming_despatches",
                schema: "einvoice",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Ettn = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SenderTaxNumber = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    SenderName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ProviderStatus = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    AnsweredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReceiptNote = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ReceiptReference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    FirstSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSyncedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_incoming_despatches", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_incoming_despatches_TenantId_CompanyId_Ettn",
                schema: "einvoice",
                table: "incoming_despatches",
                columns: new[] { "TenantId", "CompanyId", "Ettn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_incoming_despatches_TenantId_CompanyId_Id",
                schema: "einvoice",
                table: "incoming_despatches",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_incoming_despatches_TenantId_CompanyId_ReceivedAt",
                schema: "einvoice",
                table: "incoming_despatches",
                columns: new[] { "TenantId", "CompanyId", "ReceivedAt" });

            migrationBuilder.EnableCompanyRls("einvoice", "incoming_despatches");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "incoming_despatches",
                schema: "einvoice");

            migrationBuilder.DropColumn(
                name: "DespatchError",
                schema: "einvoice",
                table: "inbox_syncs");

            migrationBuilder.DropColumn(
                name: "DespatchesSyncedUntil",
                schema: "einvoice",
                table: "inbox_syncs");
        }
    }
}
