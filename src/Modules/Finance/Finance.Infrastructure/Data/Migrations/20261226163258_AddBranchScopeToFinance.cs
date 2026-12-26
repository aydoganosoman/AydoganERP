using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchScopeToFinance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_invoices_TenantId_CompanyId_Id",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_Id",
                schema: "finance",
                table: "financial_transactions");

            migrationBuilder.DropIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_Id",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.DropIndex(
                name: "IX_despatches_TenantId_CompanyId_Id",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_Id",
                schema: "finance",
                table: "customer_ledger_entries");

            migrationBuilder.DropIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_Id",
                schema: "finance",
                table: "commercial_receipts");

            migrationBuilder.DropIndex(
                name: "IX_check_notes_TenantId_CompanyId_Id",
                schema: "finance",
                table: "check_notes");

            migrationBuilder.DropIndex(
                name: "IX_account_movements_TenantId_CompanyId_Id",
                schema: "finance",
                table: "account_movements");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "TargetBranchId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Şubeler arası transfer işlemlerinde hedef şube kimliği.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AddColumn<Guid>(
                name: "BranchId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: true,
                comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");

            var requiredBranchTables = new[]
            {
                "invoices", "financial_transactions", "despatches",
                "customer_ledger_entries", "commercial_receipts", "check_notes", "account_movements"
            };
            foreach (var table in requiredBranchTables)
            {
                migrationBuilder.Sql(
                    $"UPDATE finance.\"{table}\" SET \"BranchId\" = md5('aydogan-default-branch:' || \"CompanyId\"::text)::uuid WHERE \"BranchId\" IS NULL;");
                migrationBuilder.AlterColumn<Guid>(
                    name: "BranchId",
                    schema: "finance",
                    table: table,
                    type: "uuid",
                    nullable: false,
                    oldClrType: typeof(Guid),
                    oldType: "uuid",
                    oldNullable: true,
                    comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı.");
            }

            migrationBuilder.CreateTable(
                name: "branch_snapshots",
                schema: "finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    Code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Şube kodu (master.branches.Code kopyası)."),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Şube adı (master.branches.Name kopyası)."),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false, comment: "Şirketin varsayılan şubesi olup olmadığı."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, comment: "Şubenin aktif olup olmadığı."),
                    Version = table.Column<long>(type: "bigint", nullable: false, comment: "Eski olayların yeni veriyi ezmesini önleyen sürüm numarası."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_snapshots", x => x.Id);
                },
                comment: "TenantManagement şube kartlarının Finance modülündeki eventual read-model kopyası (sıralama/filtreleme için).");

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "finance",
                columns: table => new
                {
                    MessageId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Tüketilen entegrasyon mesajının benzersiz kimliği (UUID)."),
                    Consumer = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false, comment: "Mesajı işleyen RabbitMQ tüketici sınıfının tam adı."),
                    ProcessedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Mesajın başarıyla işlendiği zaman (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inbox_messages", x => new { x.MessageId, x.Consumer });
                },
                comment: "Idempotent Inbox tablosu; tüketilen RabbitMQ entegrasyon mesajlarının aynı tüketici tarafından tekrar işlenmesini engeller.");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "invoices",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "financial_transactions",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "financial_accounts",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_despatches_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "despatches",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "customer_ledger_entries",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_check_notes_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "check_notes",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_account_movements_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "account_movements",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_snapshots_TenantId_CompanyId_Code",
                schema: "finance",
                table: "branch_snapshots",
                columns: new[] { "TenantId", "CompanyId", "Code" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_snapshots_TenantId_CompanyId_Id",
                schema: "finance",
                table: "branch_snapshots",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_inbox_messages_ProcessedOn",
                schema: "finance",
                table: "inbox_messages",
                column: "ProcessedOn");

            migrationBuilder.EnableCompanyRls("finance", "branch_snapshots");
            foreach (var table in new[]
            {
                "invoices", "despatches", "customer_ledger_entries",
                "commercial_receipts", "check_notes", "account_movements"
            })
            {
                migrationBuilder.ReplaceRlsPolicyWithBranch("finance", table);
            }
            migrationBuilder.ReplaceRlsPolicyWithOptionalBranch("finance", "financial_accounts");
            migrationBuilder.ReplaceRlsPolicyWithCrossBranch("finance", "financial_transactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in new[]
            {
                "invoices", "despatches", "customer_ledger_entries",
                "commercial_receipts", "check_notes", "account_movements",
                "financial_accounts", "financial_transactions"
            })
            {
                migrationBuilder.ReplaceRlsPolicyWithCompany("finance", table);
            }

            migrationBuilder.DropTable(
                name: "branch_snapshots",
                schema: "finance");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "finance");

            migrationBuilder.DropIndex(
                name: "IX_invoices_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "financial_transactions");

            migrationBuilder.DropIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.DropIndex(
                name: "IX_despatches_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "customer_ledger_entries");

            migrationBuilder.DropIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "commercial_receipts");

            migrationBuilder.DropIndex(
                name: "IX_check_notes_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "check_notes");

            migrationBuilder.DropIndex(
                name: "IX_account_movements_TenantId_CompanyId_BranchId_Id",
                schema: "finance",
                table: "account_movements");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "invoices");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "financial_transactions");

            migrationBuilder.DropColumn(
                name: "TargetBranchId",
                schema: "finance",
                table: "financial_transactions");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "financial_accounts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "despatches");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "customer_ledger_entries");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "commercial_receipts");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "check_notes");

            migrationBuilder.DropColumn(
                name: "BranchId",
                schema: "finance",
                table: "account_movements");

            migrationBuilder.CreateIndex(
                name: "IX_invoices_TenantId_CompanyId_Id",
                schema: "finance",
                table: "invoices",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_TenantId_CompanyId_Id",
                schema: "finance",
                table: "financial_transactions",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_accounts_TenantId_CompanyId_Id",
                schema: "finance",
                table: "financial_accounts",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_despatches_TenantId_CompanyId_Id",
                schema: "finance",
                table: "despatches",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_ledger_entries_TenantId_CompanyId_Id",
                schema: "finance",
                table: "customer_ledger_entries",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_commercial_receipts_TenantId_CompanyId_Id",
                schema: "finance",
                table: "commercial_receipts",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_check_notes_TenantId_CompanyId_Id",
                schema: "finance",
                table: "check_notes",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_account_movements_TenantId_CompanyId_Id",
                schema: "finance",
                table: "account_movements",
                columns: new[] { "TenantId", "CompanyId", "Id" });
        }
    }
}
