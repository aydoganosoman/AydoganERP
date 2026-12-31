using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Approvals.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialApprovals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "approvals");

            migrationBuilder.CreateTable(
                name: "approval_policies",
                schema: "approvals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Onay politikasının tanımlayıcı adı."),
                    DocumentType = table.Column<int>(type: "integer", nullable: false, comment: "Onay gerektiren belge türü (0: Satış Teklifi, 1: Alış Teklifi, 2: Satış Siparişi, 3: Alış Siparişi, 4: Satış Faturası, 5: Alış Faturası, 6: İrsaliye, 7: Ödeme, 8: Stok Sayımı, 99: Özel)."),
                    MinAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true, comment: "Politikanın geçerli olduğu alt tutar sınırı (NULL ise alt sınır yok)."),
                    MaxAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true, comment: "Politikanın geçerli olduğu üst tutar sınırı (NULL ise üst sınır yok)."),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true, comment: "Opsiyonel para birimi filtresi ISO 4217 kodu (NULL ise tüm para birimleri)."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Opsiyonel şube filtresi (NULL ise şirketin tüm şubeleri için geçerlidir)."),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, comment: "Politikanın aktif/kullanımda olup olmadığı."),
                    Priority = table.Column<int>(type: "integer", nullable: false, comment: "Eşleşme önceliği (yüksek değer önce değerlendirilir)."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_approval_policies", x => x.Id);
                },
                comment: "Şirket bazlı belge onay politikaları; belge türü, tutar aralığı, para birimi ve şubeye göre çok adımlı onay rotalarını tanımlar.");

            migrationBuilder.CreateTable(
                name: "approval_requests",
                schema: "approvals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı."),
                    PolicyId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Eşleşen onay politikası kimliği (eşleşme yoksa varsayılan tek adımlı akış için NULL)."),
                    DocumentType = table.Column<int>(type: "integer", nullable: false, comment: "Onaya gönderilen belge türü."),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Onaya gönderilen kaynak belgenin benzersiz kimliği."),
                    DocumentNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Kullanıcıya gösterilen kaynak belge numarası."),
                    DocumentSummary = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false, comment: "Onay gelen kutusunda gösterilen kısa belge özeti."),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Onaya konu belge tutarı."),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, comment: "Belge para birimi ISO 4217 kodu (örn. TRY)."),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Belgeyi onaya gönderen kullanıcı kimliği."),
                    RequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Onay talebinin oluşturulma zamanı (UTC)."),
                    Status = table.Column<int>(type: "integer", nullable: false, comment: "Talep durumu (0: Beklemede / Pending, 1: Onaylandı / Approved, 2: Reddedildi / Rejected, 3: İptal / Cancelled)."),
                    CurrentStepOrder = table.Column<int>(type: "integer", nullable: false, comment: "Aktif bekleyen onay adım sıra numarası (1 tabanlı)."),
                    TotalSteps = table.Column<int>(type: "integer", nullable: false, comment: "Talebin tamamlanması için gereken toplam onay adım sayısı."),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Talebin onay, red veya iptal ile sonuçlandığı zaman (UTC)."),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Talebi sonuçlandıran kullanıcı kimliği."),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Red veya iptal gerekçesi.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_approval_requests", x => x.Id);
                },
                comment: "Merkezi onay gelen kutusundaki belge onay talepleri; her belge için aynı anda en fazla bir bekleyen (Pending) talep bulunabilir.");

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "approvals",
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

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "approvals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Outbox mesajının benzersiz kimliği (UUID)."),
                    EventType = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, comment: "Entegrasyon olayının tam .NET tip adı (AssemblyQualifiedName)."),
                    Payload = table.Column<string>(type: "jsonb", nullable: false, comment: "RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB)."),
                    OccurredOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC)."),
                    ProcessedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi."),
                    FailedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC)."),
                    LockedUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC)."),
                    RetryCount = table.Column<int>(type: "integer", nullable: false, comment: "Başarısız yayınlama deneme sayısı."),
                    Error = table.Column<string>(type: "text", nullable: true, comment: "Son başarısız denemenin hata mesajı veya istisna detayı.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.Id);
                },
                comment: "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar.");

            migrationBuilder.CreateTable(
                name: "approval_policy_steps",
                schema: "approvals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    PolicyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Bağlı onay politikası kimliği (approvals.approval_policies.Id)."),
                    StepOrder = table.Column<int>(type: "integer", nullable: false, comment: "1 tabanlı onay adım sıra numarası."),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Onay adımının açıklayıcı adı (örn. Şube Müdürü Onayı)."),
                    ApproverRoleName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Bu adımı onaylamaya yetkili rol adı (opsiyonel)."),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Bu adımı onaylamaya atanmış özel kullanıcı kimliği (opsiyonel)."),
                    RequireAll = table.Column<bool>(type: "boolean", nullable: false, comment: "Adımdaki tüm onaylayıcıların onayının gerekip gerekmediği.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_approval_policy_steps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_approval_policy_steps_approval_policies_PolicyId",
                        column: x => x.PolicyId,
                        principalSchema: "approvals",
                        principalTable: "approval_policies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Bir onay politikasına bağlı sıralı onay adımları.");

            migrationBuilder.CreateTable(
                name: "approval_decisions",
                schema: "approvals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı."),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Bağlı onay talebi kimliği (approvals.approval_requests.Id)."),
                    StepOrder = table.Column<int>(type: "integer", nullable: false, comment: "Kararın verildiği onay adım sıra numarası."),
                    Action = table.Column<int>(type: "integer", nullable: false, comment: "Aksiyon türü (0: Gönderildi / Submitted, 1: Onaylandı / Approved, 2: Reddedildi / Rejected, 3: İptal / Cancelled)."),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Aksiyonu gerçekleştiren kullanıcı kimliği."),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Karara ilişkin opsiyonel açıklama veya red gerekçesi."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_approval_decisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_approval_decisions_approval_requests_RequestId",
                        column: x => x.RequestId,
                        principalSchema: "approvals",
                        principalTable: "approval_requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Onay talepleri üzerinde gerçekleştirilen gönderme, onaylama, red ve iptal aksiyonlarının değiştirilemez denetim günlüğü.");

            migrationBuilder.CreateIndex(
                name: "IX_approval_decisions_RequestId_CreatedAtUtc",
                schema: "approvals",
                table: "approval_decisions",
                columns: new[] { "RequestId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_decisions_TenantId_CompanyId_BranchId_Id",
                schema: "approvals",
                table: "approval_decisions",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_policies_CompanyId_DocumentType_IsActive_Priority",
                schema: "approvals",
                table: "approval_policies",
                columns: new[] { "CompanyId", "DocumentType", "IsActive", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_policies_TenantId_CompanyId_Id",
                schema: "approvals",
                table: "approval_policies",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_policy_steps_PolicyId_StepOrder",
                schema: "approvals",
                table: "approval_policy_steps",
                columns: new[] { "PolicyId", "StepOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_approval_policy_steps_TenantId_CompanyId_Id",
                schema: "approvals",
                table: "approval_policy_steps",
                columns: new[] { "TenantId", "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_CompanyId_DocumentType_DocumentId",
                schema: "approvals",
                table: "approval_requests",
                columns: new[] { "CompanyId", "DocumentType", "DocumentId" },
                unique: true,
                filter: "\"Status\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_CompanyId_Status_RequestedAtUtc",
                schema: "approvals",
                table: "approval_requests",
                columns: new[] { "CompanyId", "Status", "RequestedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_approval_requests_TenantId_CompanyId_BranchId_Id",
                schema: "approvals",
                table: "approval_requests",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_inbox_messages_ProcessedOn",
                schema: "approvals",
                table: "inbox_messages",
                column: "ProcessedOn");

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_OccurredOn",
                schema: "approvals",
                table: "outbox_messages",
                column: "OccurredOn",
                filter: "\"ProcessedOn\" IS NULL AND \"FailedOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_ProcessedOn",
                schema: "approvals",
                table: "outbox_messages",
                column: "ProcessedOn",
                filter: "\"ProcessedOn\" IS NOT NULL");

            migrationBuilder.EnableCompanyRls("approvals", "approval_policies");
            migrationBuilder.EnableCompanyRls("approvals", "approval_policy_steps");
            migrationBuilder.EnableBranchRls("approvals", "approval_requests");
            migrationBuilder.EnableBranchRls("approvals", "approval_decisions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "approval_decisions",
                schema: "approvals");

            migrationBuilder.DropTable(
                name: "approval_policy_steps",
                schema: "approvals");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "approvals");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "approvals");

            migrationBuilder.DropTable(
                name: "approval_requests",
                schema: "approvals");

            migrationBuilder.DropTable(
                name: "approval_policies",
                schema: "approvals");
        }
    }
}
