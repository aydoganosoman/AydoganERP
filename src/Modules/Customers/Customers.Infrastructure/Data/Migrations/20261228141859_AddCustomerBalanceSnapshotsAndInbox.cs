using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Customers.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerBalanceSnapshotsAndInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customer_balance_snapshots",
                schema: "customers",
                columns: table => new
                {
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Cari kimliği (customers.customers.Id; birincil anahtar)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    DebitTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Tüm para birimlerinin TRY karşılığı toplam borç tutarı."),
                    CreditTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Tüm para birimlerinin TRY karşılığı toplam alacak tutarı."),
                    Balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Net TRY bakiye (Borç - Alacak; pozitif = cari bize borçlu)."),
                    CurrencyBalances = table.Column<string>(type: "jsonb", nullable: false, comment: "Para birimi bazlı borç/alacak/bakiye özeti (JSONB dizi)."),
                    Version = table.Column<long>(type: "bigint", nullable: false, comment: "Eski/tekrarlanan olayların yeni veriyi ezmesini önleyen sürüm damgası."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_balance_snapshots", x => x.CustomerId);
                },
                comment: "Finance modülündeki cari borç/alacak/bakiye toplamlarının Customers modülündeki eventual read-model kopyası.");

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "customers",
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
                name: "IX_customer_balance_snapshots_TenantId_CompanyId_Balance",
                schema: "customers",
                table: "customer_balance_snapshots",
                columns: new[] { "TenantId", "CompanyId", "Balance" });

            migrationBuilder.CreateIndex(
                name: "IX_inbox_messages_ProcessedOn",
                schema: "customers",
                table: "inbox_messages",
                column: "ProcessedOn");

            migrationBuilder.EnableCompanyRls("customers", "customer_balance_snapshots");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer_balance_snapshots",
                schema: "customers");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "customers");
        }
    }
}
