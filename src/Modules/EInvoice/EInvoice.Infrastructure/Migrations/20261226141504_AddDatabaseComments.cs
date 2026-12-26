using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EInvoice.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA einvoice IS 'E-Fatura, E-Arşiv ve E-İrsaliye entegratör gönderimleri, gelen kutusu belgeleri, irsaliye yanıtları ve senkronizasyon kayıtları.';"
            );
            migrationBuilder.Sql(
                "COMMENT ON COLUMN einvoice.despatch_answers.\"Lines\" IS 'İrsaliye yanıtındaki satır bazlı kabul, red ve eksik miktar detayları (JSON dizisi).';"
            );
            migrationBuilder.AlterTable(
                name: "submissions",
                schema: "einvoice",
                comment: "Giden e-Fatura, e-Arşiv ve e-İrsaliye belgelerinin özel entegratöre gönderim kuyruğu, durum takibi ve yeniden deneme kayıtları.");

            migrationBuilder.AlterTable(
                name: "incoming_invoices",
                schema: "einvoice",
                comment: "Entegratörden senkronize edilen gelen e-Faturalar (alış faturaları), ticari kabul/red yanıt durumları ve ERP alış faturası eşleşmeleri.");

            migrationBuilder.AlterTable(
                name: "incoming_despatches",
                schema: "einvoice",
                comment: "Entegratörden senkronize edilen gelen e-İrsaliyeler, irsaliye yanıtı (kabul/red/eksik) ve depo mal kabul fişi eşleşmeleri.");

            migrationBuilder.AlterTable(
                name: "inbox_syncs",
                schema: "einvoice",
                comment: "Şirket başına bir adet tutulan gelen kutusu (e-Fatura ve e-İrsaliye) arka plan senkronizasyon imleci ve hata durumu.");

            migrationBuilder.AlterTable(
                name: "despatch_answers",
                schema: "einvoice",
                comment: "Giden e-İrsaliyelere alıcılar tarafından gönderilen irsaliye yanıtları (ReceiptAdvice — teslim alınan/reddedilen/eksik kalemler).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "StatusChecks",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                comment: "Toplam durum sorgulama sayısı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                comment: "Gönderim yaşam döngüsü durumu (1: Kuyrukta / Queued, 2: İşleniyor / Processing, 3: İletildi / Delivered, 4: Kabul Edildi / Accepted, 5: Reddedildi / Rejected, 6: Hatalı / Failed, 7: İptal Edildi / Cancelled).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SentAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Belgenin entegratöre başarıyla gönderildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "SendAttempts",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                comment: "Toplam gönderim deneme sayısı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "QueuedAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Gönderimin kuyruğa alındığı zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderStatus",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Entegratörden/GİB'den dönen ham durum kodu veya mesajı.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderReference",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                comment: "Entegratör tarafındaki tekil belge/işlem referans numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Kullanılan özel entegratör kodu (örn. MySoft, Bien, AydoganGateway).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<DateTime>(
                name: "NextAttemptAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Bir sonraki otomatik gönderim/sorgu deneme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LeasedUntil",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Arka plan işleyicinin kayıt üzerindeki geçici kilit bitiş zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastCheckedAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Entegratörden en son durum sorgusu yapılan zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                comment: "Kaynak belge kimliği (finance.invoices.Id veya e-irsaliye için finance.despatches.Id; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                comment: "Belgenin evrensel tekil tanımlama numarası (ETTN / UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "GİB seri numaralı belge numarası (örn. ABC2026000000001).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<int>(
                name: "DocumentKind",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                comment: "Giden belge türü (1: E-Fatura / EInvoice, 2: E-Arşiv / EArchive, 3: E-İrsaliye / EDespatch).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Detail",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Hata, red veya işlem detay açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<bool>(
                name: "AwaitsBuyerAnswer",
                schema: "einvoice",
                table: "submissions",
                type: "boolean",
                nullable: false,
                comment: "Ticari e-faturada alıcıdan kabul/red yanıtı beklenip beklenmediği.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "TaxTotal",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "Toplam vergi/KDV tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "TaxExclusiveAmount",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "KDV hariç (matrah) toplam tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "integer",
                nullable: false,
                comment: "Gelen fatura durumu (1: Alındı / Received, 2: Yanıt Bekliyor / AwaitingAnswer, 3: Kabul Edildi / Accepted, 4: Reddedildi / Rejected, 5: İptal Edildi / Cancelled).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "SenderTaxNumber",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(11)",
                maxLength: 11,
                nullable: false,
                comment: "Gönderici (tedarikçi) VKN veya TCKN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11);

            migrationBuilder.AlterColumn<string>(
                name: "SenderName",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Gönderici (tedarikçi) resmi unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReceivedAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Belgenin GİB/entegratör gelen kutusuna düştüğü zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "PurchaseInvoiceId",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: true,
                comment: "ERP'de alış faturası olarak içeri alındıysa bağlı fatura kimliği (finance.invoices.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderStatus",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                comment: "Entegratörden gelen ham durum bilgisi.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Belgeyi getiren özel entegratör kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Profile",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "GİB fatura senaryosu (örn. TEMELFATURA, TICARIFATURA).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<decimal>(
                name: "PayableAmount",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "Ödenecek genel toplam tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastSyncedAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Entegratörle en son güncellendiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "IssueDate",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "date",
                nullable: false,
                comment: "Fatura düzenlenme tarihi.",
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceTypeCode",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "GİB fatura tipi kodu (örn. SATIS, IADE, TEVKIFAT, ISTISNA).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FirstSeenAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın sistem tarafından ilk görüldüğü zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                comment: "Fatura döviz kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                comment: "Gelen faturanın evrensel tekil tanımlama numarası (ETTN).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Satıcının kestiği GİB fatura numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Detail",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Durum veya hata detay açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Fatura para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AnsweredAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Kabul veya red yanıtının gönderildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AnswerReason",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Ticari fatura red/kabul yanıtında girilen gerekçe.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "StockVoucherId",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: true,
                comment: "Mal kabul yapıldıysa oluşan stok giriş fişi kimliği (inventory.stock_vouchers.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "integer",
                nullable: false,
                comment: "Gelen irsaliye durumu (1: Yanıt Bekliyor / AwaitingReceipt, 2: Yanıtlandı / Answered, 3: İptal Edildi / Cancelled).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "SenderTaxNumber",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(11)",
                maxLength: 11,
                nullable: false,
                comment: "Gönderici VKN veya TCKN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11);

            migrationBuilder.AlterColumn<string>(
                name: "SenderName",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Gönderici resmi unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReceivedAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: false,
                comment: "İrsaliyenin gelen kutusuna düştüğü zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "ReceiptReference",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "İrsaliye yanıtı belge numarası/referansı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReceiptNote",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "İrsaliye yanıtında (ReceiptAdvice) girilen mal kabul notu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderStatus",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                comment: "Entegratörden gelen ham durum bilgisi.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Belgeyi getiren özel entegratör kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastSyncedAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Entegratörle en son güncellendiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "IssueDate",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "date",
                nullable: false,
                comment: "İrsaliye düzenlenme tarihi.",
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FirstSeenAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın sistem tarafından ilk görüldüğü zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                comment: "Gelen irsaliyenin evrensel tekil tanımlama numarası (ETTN).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Göndericinin kestiği e-İrsaliye numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DeliveredAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Fiili teslim/teslim alma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AnsweredAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: true,
                comment: "İrsaliye yanıtının gönderildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SyncedUntil",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Gelen e-Faturaların en son tarandığı tarih/saat sınırı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Senkronize edilen özel entegratör kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "NextSyncAt",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Bir sonraki planlanan senkronizasyon zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LeasedUntil",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Arka plan işleyicinin geçici kilit bitiş zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastSyncedAt",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Son başarılı senkronizasyon zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastError",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Son e-Fatura senkronizasyon hatası.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Failures",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "integer",
                nullable: false,
                comment: "Ardışık başarısız senkronizasyon sayısı (geri çekilme / backoff için).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DespatchesSyncedUntil",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Gelen e-İrsaliyelerin en son tarandığı tarih/saat sınırı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DespatchError",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Son e-İrsaliye senkronizasyon hatası.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Number",
                schema: "einvoice",
                table: "despatch_answers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "İrsaliye yanıt belgesi numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "einvoice",
                table: "despatch_answers",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                comment: "Alıcının genel kabul/eksik/red notu.",
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "IssuedAt",
                schema: "einvoice",
                table: "despatch_answers",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Yanıt belgesinin düzenlenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FetchedAt",
                schema: "einvoice",
                table: "despatch_answers",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Yanıtın entegratörden çekildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: true,
                comment: "Alıcının gönderdiği irsaliye yanıtının ETTN numarası.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DespatchId",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                comment: "İlişkili giden irsaliye kimliği (finance.despatches.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DeliveredAt",
                schema: "einvoice",
                table: "despatch_answers",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Alıcının beyan ettiği teslim zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON COLUMN einvoice.despatch_answers.\"Lines\" IS NULL;");
            migrationBuilder.Sql("COMMENT ON SCHEMA einvoice IS NULL;");
            migrationBuilder.AlterTable(
                name: "submissions",
                schema: "einvoice",
                oldComment: "Giden e-Fatura, e-Arşiv ve e-İrsaliye belgelerinin özel entegratöre gönderim kuyruğu, durum takibi ve yeniden deneme kayıtları.");

            migrationBuilder.AlterTable(
                name: "incoming_invoices",
                schema: "einvoice",
                oldComment: "Entegratörden senkronize edilen gelen e-Faturalar (alış faturaları), ticari kabul/red yanıt durumları ve ERP alış faturası eşleşmeleri.");

            migrationBuilder.AlterTable(
                name: "incoming_despatches",
                schema: "einvoice",
                oldComment: "Entegratörden senkronize edilen gelen e-İrsaliyeler, irsaliye yanıtı (kabul/red/eksik) ve depo mal kabul fişi eşleşmeleri.");

            migrationBuilder.AlterTable(
                name: "inbox_syncs",
                schema: "einvoice",
                oldComment: "Şirket başına bir adet tutulan gelen kutusu (e-Fatura ve e-İrsaliye) arka plan senkronizasyon imleci ve hata durumu.");

            migrationBuilder.AlterTable(
                name: "despatch_answers",
                schema: "einvoice",
                oldComment: "Giden e-İrsaliyelere alıcılar tarafından gönderilen irsaliye yanıtları (ReceiptAdvice — teslim alınan/reddedilen/eksik kalemler).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "StatusChecks",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Toplam durum sorgulama sayısı.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Gönderim yaşam döngüsü durumu (1: Kuyrukta / Queued, 2: İşleniyor / Processing, 3: İletildi / Delivered, 4: Kabul Edildi / Accepted, 5: Reddedildi / Rejected, 6: Hatalı / Failed, 7: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SentAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Belgenin entegratöre başarıyla gönderildiği zaman (UTC).");

            migrationBuilder.AlterColumn<int>(
                name: "SendAttempts",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Toplam gönderim deneme sayısı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "QueuedAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Gönderimin kuyruğa alındığı zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderStatus",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Entegratörden/GİB'den dönen ham durum kodu veya mesajı.");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderReference",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true,
                oldComment: "Entegratör tarafındaki tekil belge/işlem referans numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Kullanılan özel entegratör kodu (örn. MySoft, Bien, AydoganGateway).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "NextAttemptAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Bir sonraki otomatik gönderim/sorgu deneme zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LeasedUntil",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Arka plan işleyicinin kayıt üzerindeki geçici kilit bitiş zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastCheckedAt",
                schema: "einvoice",
                table: "submissions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Entegratörden en son durum sorgusu yapılan zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaynak belge kimliği (finance.invoices.Id veya e-irsaliye için finance.despatches.Id; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Belgenin evrensel tekil tanımlama numarası (ETTN / UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "GİB seri numaralı belge numarası (örn. ABC2026000000001).");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentKind",
                schema: "einvoice",
                table: "submissions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Giden belge türü (1: E-Fatura / EInvoice, 2: E-Arşiv / EArchive, 3: E-İrsaliye / EDespatch).");

            migrationBuilder.AlterColumn<string>(
                name: "Detail",
                schema: "einvoice",
                table: "submissions",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Hata, red veya işlem detay açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<bool>(
                name: "AwaitsBuyerAnswer",
                schema: "einvoice",
                table: "submissions",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Ticari e-faturada alıcıdan kabul/red yanıtı beklenip beklenmediği.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "submissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "TaxTotal",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "Toplam vergi/KDV tutarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "TaxExclusiveAmount",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "KDV hariç (matrah) toplam tutar.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Gelen fatura durumu (1: Alındı / Received, 2: Yanıt Bekliyor / AwaitingAnswer, 3: Kabul Edildi / Accepted, 4: Reddedildi / Rejected, 5: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<string>(
                name: "SenderTaxNumber",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(11)",
                maxLength: 11,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldComment: "Gönderici (tedarikçi) VKN veya TCKN numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "SenderName",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Gönderici (tedarikçi) resmi unvanı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReceivedAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Belgenin GİB/entegratör gelen kutusuna düştüğü zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "PurchaseInvoiceId",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "ERP'de alış faturası olarak içeri alındıysa bağlı fatura kimliği (finance.invoices.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderStatus",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true,
                oldComment: "Entegratörden gelen ham durum bilgisi.");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Belgeyi getiren özel entegratör kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "Profile",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "GİB fatura senaryosu (örn. TEMELFATURA, TICARIFATURA).");

            migrationBuilder.AlterColumn<decimal>(
                name: "PayableAmount",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "Ödenecek genel toplam tutar.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastSyncedAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Entegratörle en son güncellendiği zaman (UTC).");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "IssueDate",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldComment: "Fatura düzenlenme tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "InvoiceTypeCode",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "GİB fatura tipi kodu (örn. SATIS, IADE, TEVKIFAT, ISTISNA).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FirstSeenAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın sistem tarafından ilk görüldüğü zaman (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true,
                oldComment: "Fatura döviz kuru.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Gelen faturanın evrensel tekil tanımlama numarası (ETTN).");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Satıcının kestiği GİB fatura numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Detail",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Durum veya hata detay açıklaması.");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Fatura para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AnsweredAt",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Kabul veya red yanıtının gönderildiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "AnswerReason",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Ticari fatura red/kabul yanıtında girilen gerekçe.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "incoming_invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "StockVoucherId",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Mal kabul yapıldıysa oluşan stok giriş fişi kimliği (inventory.stock_vouchers.Id referansı).");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Gelen irsaliye durumu (1: Yanıt Bekliyor / AwaitingReceipt, 2: Yanıtlandı / Answered, 3: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<string>(
                name: "SenderTaxNumber",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(11)",
                maxLength: 11,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldComment: "Gönderici VKN veya TCKN numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "SenderName",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Gönderici resmi unvanı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReceivedAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "İrsaliyenin gelen kutusuna düştüğü zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "ReceiptReference",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "İrsaliye yanıtı belge numarası/referansı.");

            migrationBuilder.AlterColumn<string>(
                name: "ReceiptNote",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "İrsaliye yanıtında (ReceiptAdvice) girilen mal kabul notu.");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderStatus",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true,
                oldComment: "Entegratörden gelen ham durum bilgisi.");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Belgeyi getiren özel entegratör kodu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastSyncedAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Entegratörle en son güncellendiği zaman (UTC).");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "IssueDate",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldComment: "İrsaliye düzenlenme tarihi.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FirstSeenAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın sistem tarafından ilk görüldüğü zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Gelen irsaliyenin evrensel tekil tanımlama numarası (ETTN).");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Göndericinin kestiği e-İrsaliye numarası.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DeliveredAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Fiili teslim/teslim alma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AnsweredAt",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "İrsaliye yanıtının gönderildiği zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "incoming_despatches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "SyncedUntil",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Gelen e-Faturaların en son tarandığı tarih/saat sınırı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderKey",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Senkronize edilen özel entegratör kodu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "NextSyncAt",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Bir sonraki planlanan senkronizasyon zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LeasedUntil",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Arka plan işleyicinin geçici kilit bitiş zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LastSyncedAt",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Son başarılı senkronizasyon zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "LastError",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Son e-Fatura senkronizasyon hatası.");

            migrationBuilder.AlterColumn<int>(
                name: "Failures",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Ardışık başarısız senkronizasyon sayısı (geri çekilme / backoff için).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DespatchesSyncedUntil",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Gelen e-İrsaliyelerin en son tarandığı tarih/saat sınırı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "DespatchError",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Son e-İrsaliye senkronizasyon hatası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "inbox_syncs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Number",
                schema: "einvoice",
                table: "despatch_answers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "İrsaliye yanıt belgesi numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "einvoice",
                table: "despatch_answers",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true,
                oldComment: "Alıcının genel kabul/eksik/red notu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "IssuedAt",
                schema: "einvoice",
                table: "despatch_answers",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Yanıt belgesinin düzenlenme zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FetchedAt",
                schema: "einvoice",
                table: "despatch_answers",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Yanıtın entegratörden çekildiği zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Alıcının gönderdiği irsaliye yanıtının ETTN numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "DespatchId",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "İlişkili giden irsaliye kimliği (finance.despatches.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DeliveredAt",
                schema: "einvoice",
                table: "despatch_answers",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Alıcının beyan ettiği teslim zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "einvoice",
                table: "despatch_answers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
