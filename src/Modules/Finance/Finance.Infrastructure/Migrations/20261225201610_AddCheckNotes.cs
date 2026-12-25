using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "check_note_histories",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CheckNoteId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<short>(type: "smallint", nullable: true),
                    ToStatus = table.Column<short>(type: "smallint", nullable: false),
                    EventDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    CounterpartyCustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_check_note_histories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "check_notes",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<short>(type: "smallint", nullable: false),
                    Direction = table.Column<short>(type: "smallint", nullable: false),
                    Status = table.Column<short>(type: "smallint", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PortfolioNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    IssueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    TryAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    BankCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    BankName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    BranchName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DrawerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    BankAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    EndorsedToCustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    SettlementTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_check_notes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_check_note_histories_TenantId_CompanyId_CheckNoteId_EventDa~",
                schema: "finance",
                table: "check_note_histories",
                columns: new[] { "TenantId", "CompanyId", "CheckNoteId", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_check_note_histories_TenantId_CompanyId_Id",
                schema: "finance",
                table: "check_note_histories",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_check_notes_TenantId_CompanyId_CustomerId_DueDate",
                schema: "finance",
                table: "check_notes",
                columns: new[] { "TenantId", "CompanyId", "CustomerId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_check_notes_TenantId_CompanyId_Direction_Status_DueDate",
                schema: "finance",
                table: "check_notes",
                columns: new[] { "TenantId", "CompanyId", "Direction", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_check_notes_TenantId_CompanyId_Id",
                schema: "finance",
                table: "check_notes",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.EnableCompanyRls("finance", "check_notes");
            migrationBuilder.EnableCompanyRls("finance", "check_note_histories");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "check_note_histories",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "check_notes",
                schema: "finance");
        }
    }
}
