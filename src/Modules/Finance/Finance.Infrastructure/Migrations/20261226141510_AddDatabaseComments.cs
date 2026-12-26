using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA finance IS 'Fatura, irsaliye, ticari/perakende fiş, kasa/banka/POS hesapları, finansal işlemler, cari ekstre/bakiye, ödeme eşleştirme ve çek/senet yönetimi.';"
            );
            migrationBuilder.Sql(
                "COMMENT ON COLUMN finance.invoices.\"DespatchReferences\" IS 'Faturaya bağlı irsaliye numara ve tarih referansları (JSON dizisi: Number, Date).';"
            );
            migrationBuilder.Sql(
                "COMMENT ON COLUMN finance.invoice_lines.\"Discounts\" IS 'Fatura satırına uygulanan kademeli iskonto adımları (JSON dizisi).';"
            );
            migrationBuilder.Sql(
                "COMMENT ON COLUMN finance.commercial_receipt_lines.\"Discounts\" IS 'Ticari/perakende fiş satırına uygulanan kademeli iskonto adımları (JSON dizisi).';"
            );
            migrationBuilder.AlterTable(
                name: "vehicles",
                schema: "finance",
                comment: "E-İrsaliye sevkiyatlarında kullanılan araç ve dorse/römork plaka tanımları.");

            migrationBuilder.AlterTable(
                name: "supplier_products",
                schema: "finance",
                comment: "Gelen e-faturalardaki tedarikçi ürün kodu/açıklaması ile ERP ürün kartı arasındaki öğrenilmiş eşleştirme tablosu.");

            migrationBuilder.AlterTable(
                name: "payment_allocations",
                schema: "finance",
                comment: "Tahsilat ve ödeme işlemlerinin faturalarla eşleştirilmesi (fatura kapama / mahsup) tablosu.");

            migrationBuilder.AlterTable(
                name: "outbox_messages",
                schema: "finance",
                comment: "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar.");

            migrationBuilder.AlterTable(
                name: "invoices",
                schema: "finance",
                comment: "Resmi satış ve alış faturaları (e-Fatura, e-Arşiv ve kağıt fatura) başlık tablosu; tutarlar, vergiler, ödeme durumu ve taraf anlık görüntüsünü tutar.");

            migrationBuilder.AlterTable(
                name: "invoice_lines",
                schema: "finance",
                comment: "Fatura satır kalemleri; ürün/hizmet, miktar, birim fiyat, iskonto, KDV, istisna, tevkifat ve GTİP bilgilerini içerir.");

            migrationBuilder.AlterTable(
                name: "financial_transactions",
                schema: "finance",
                comment: "Kasa/banka/POS tahsilat, ödeme, virman, gelir/gider, çek tahsil/ödeme ve ters kayıt işlemleri başlık tablosu.");

            migrationBuilder.AlterTable(
                name: "financial_accounts",
                schema: "finance",
                comment: "Şirketin nakit kasa, banka, POS, kredi kartı ve yemek kartı hesap tanımları ve anlık bakiyeleri.");

            migrationBuilder.AlterTable(
                name: "drivers",
                schema: "finance",
                comment: "E-İrsaliye sevkiyatlarında hızlı seçim için tanımlı sürücü kartları.");

            migrationBuilder.AlterTable(
                name: "despatches",
                schema: "finance",
                comment: "Giden sevk irsaliyeleri (e-İrsaliye); teslimat adresi, taşıyıcı/sürücü/araç bilgileri ve faturalandırma bağlantısını tutar.");

            migrationBuilder.AlterTable(
                name: "despatch_lines",
                schema: "finance",
                comment: "Sevk irsaliyesi ürün/miktar satırları.");

            migrationBuilder.AlterTable(
                name: "customer_ledger_entries",
                schema: "finance",
                comment: "Cari hesap ekstre/hareket defteri (resmi faturalar, gayriresmi ticari fişler, tahsilat, ödeme, çek/senet ve ters kayıtlar).");

            migrationBuilder.AlterTable(
                name: "customer_balances",
                schema: "finance",
                comment: "Cari x para birimi bazında anlık borç, alacak ve net bakiye özeti (eşzamanlılık için FOR UPDATE ile kilitlenir).");

            migrationBuilder.AlterTable(
                name: "commercial_receipts",
                schema: "finance",
                comment: "Resmi GİB faturası dışındaki alış/satış/iade ticari fişleri ve perakende hızlı satış (POS) fişleri başlık tablosu.");

            migrationBuilder.AlterTable(
                name: "commercial_receipt_sequences",
                schema: "finance",
                comment: "Ticari ve perakende fiş türleri için yıl ve ön ek bazlı atomik sıra numarası sayaç tablosu.");

            migrationBuilder.AlterTable(
                name: "commercial_receipt_payments",
                schema: "finance",
                comment: "Ticari/perakende fişe ait parçalı veya tekli ödemeler (nakit alınan/para üstü, POS provizyon bilgileriyle).");

            migrationBuilder.AlterTable(
                name: "commercial_receipt_lines",
                schema: "finance",
                comment: "Ticari ve perakende satış/alış fişi satır kalemleri.");

            migrationBuilder.AlterTable(
                name: "check_notes",
                schema: "finance",
                comment: "Alınan ve verilen çek/senet portföy kartları; vade, banka, keşideci ve güncel yaşam döngüsü durumunu tutar.");

            migrationBuilder.AlterTable(
                name: "check_note_histories",
                schema: "finance",
                comment: "Çek ve senetlerin tüm durum geçişlerinin (portföy, banka tahsil, ciro, karşılıksız, ödeme vb.) tarihçesi.");

            migrationBuilder.AlterTable(
                name: "account_movements",
                schema: "finance",
                comment: "Finansal hesap (kasa/banka/POS) bazlı append-only giriş-çıkış hareket defteri ve işlem sonrası yürüyen bakiye.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "vehicles",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "PlateNumber",
                schema: "finance",
                table: "vehicles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                comment: "Araç veya dorse plaka numarası (şirket içinde benzersiz).",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                schema: "finance",
                table: "vehicles",
                type: "integer",
                nullable: false,
                comment: "Araç türü (1: Araç/Çekici / Vehicle, 2: Dorse/Römork / Trailer).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "finance",
                table: "vehicles",
                type: "boolean",
                nullable: false,
                comment: "Kaydın aktif/seçilebilir olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "vehicles",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "vehicles",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "SupplierTaxNumber",
                schema: "finance",
                table: "supplier_products",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                comment: "Tedarikçinin VKN veya TCKN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "SupplierKey",
                schema: "finance",
                table: "supplier_products",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                comment: "Tedarikçi faturasındaki ürün kodu/barkod/açıklamadan üretilen normalleştirilmiş eşleştirme anahtarı.",
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: true,
                comment: "Eşleşen ERP ürün kimliği (inventory.products.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                comment: "Bağlı tahsilat/ödeme işlemi kimliği (finance.financial_transactions.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                comment: "Kapatılan fatura kimliği (finance.invoices.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "payment_allocations",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Mahsup para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AllocatedAtUtc",
                schema: "finance",
                table: "payment_allocations",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Eşleştirmenin yapıldığı zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "AllocatedAmount",
                schema: "finance",
                table: "payment_allocations",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Faturaya mahsup edilen tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "RetryCount",
                schema: "finance",
                table: "outbox_messages",
                type: "integer",
                nullable: false,
                comment: "Başarısız yayınlama deneme sayısı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                schema: "finance",
                table: "outbox_messages",
                type: "jsonb",
                nullable: false,
                comment: "RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB).",
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<DateTime>(
                name: "OccurredOn",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockedUntil",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FailedOn",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "finance",
                table: "outbox_messages",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Entegrasyon olayının tam .NET tip adı (AssemblyQualifiedName).",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "Error",
                schema: "finance",
                table: "outbox_messages",
                type: "text",
                nullable: true,
                comment: "Son başarısız denemenin hata mesajı veya istisna detayı.",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "outbox_messages",
                type: "uuid",
                nullable: false,
                comment: "Outbox mesajının benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "WithholdingTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Toplam KDV tevkifat tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Stok hareketlerinde kullanılacak varsayılan depo kimliği (inventory.warehouses.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "VatTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Toplam hesaplanan KDV tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "TransportModeCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true,
                comment: "Taşıma modu kodu (örn. 1: Deniz, 3: Kara, 4: Hava).",
                oldClrType: typeof(string),
                oldType: "character varying(2)",
                oldMaxLength: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Total",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Vergiler dahil genel fatura tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "invoices",
                type: "uuid[]",
                nullable: false,
                comment: "Belge etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).",
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]");

            migrationBuilder.AlterColumn<decimal>(
                name: "SubTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "İskonto öncesi ara toplam (brüt tutar).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                comment: "Fatura yaşam döngüsü durumu (0: Taslak / Draft, 1: Kesildi-Onaylandı / Issued, 2: İptal Edildi / Cancelled).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<int>(
                name: "Scenario",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: true,
                comment: "GİB fatura senaryosu (1: Temel / Basic, 2: Ticari / Commercial, 3: Yolcu Beraber / PassengerAccompanied, 4: İhracat / Export, 6: Kamu / Public, 7: E-Arşiv / EArchive).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "RoundingAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Yuvarlama farkı tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "ReturnInvoiceNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "İade faturasında referans verilen asıl fatura numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReturnInvoiceDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                comment: "İade faturasında referans verilen asıl fatura tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "ReplacesDespatch",
                schema: "finance",
                table: "invoices",
                type: "boolean",
                nullable: false,
                comment: "Faturanın irsaliye yerine geçip geçmediği.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<short>(
                name: "PaymentStatus",
                schema: "finance",
                table: "invoices",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0,
                comment: "Ödeme durumu (0: Ödenmedi / Unpaid, 1: Kısmi Ödendi / PartiallyPaid, 2: Ödendi / Paid).",
                oldClrType: typeof(short),
                oldType: "smallint",
                oldDefaultValue: (short)0);

            migrationBuilder.AlterColumn<string>(
                name: "PaymentNote",
                schema: "finance",
                table: "invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Ödeme açıklaması/koşulu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PaymentMeansCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true,
                comment: "UN/ECE ödeme aracı kodu (örn. 30: Havale, 10: Nakit, 48: Kredi Kartı).",
                oldClrType: typeof(string),
                oldType: "character varying(4)",
                oldMaxLength: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PaymentIban",
                schema: "finance",
                table: "invoices",
                type: "character varying(34)",
                maxLength: 34,
                nullable: true,
                comment: "Faturada yazan ödeme IBAN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(34)",
                oldMaxLength: 34,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "PaymentDueDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Ödeme vade tarihi (e-belge XML PaymentTerms).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "PayableTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Tevkifat düşüldükten sonra ödenecek net tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxOffice",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki vergi dairesi adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Belge anlık görüntüsündeki taraf VKN/TCKN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyPkAlias",
                schema: "finance",
                table: "invoices",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Belge gönderiminde kullanılan GİB posta kutusu (PK) etiketi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyPhone",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Belge anlık görüntüsündeki telefon numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyName",
                schema: "finance",
                table: "invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Belge anlık görüntüsündeki taraf resmi unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyEmail",
                schema: "finance",
                table: "invoices",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Belge anlık görüntüsündeki e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyDistrict",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki ilçe adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyCountry",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki ülke adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyCity",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki il adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyAddressLine",
                schema: "finance",
                table: "invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Belge anlık görüntüsündeki açık adres.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "PaidAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Tahsis edilmiş toplam ödeme/tahsilat tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "OrderNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "İlişkili sipariş numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "OrderDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                comment: "İlişkili sipariş tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "invoices",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                comment: "Fatura notları.",
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                comment: "Fatura türü (1: Satış / Sale, 2: İade / Return, 3: Tevkifat / Withholding, 4: İstisna / Exception, 5: Özel Matrah / SpecialBase, 6: İhraç Kayıtlı / ExportRegistered).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "IssueTime",
                schema: "finance",
                table: "invoices",
                type: "time without time zone",
                nullable: true,
                comment: "Fatura düzenlenme saati (Türkiye yerel saati).",
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "InvoiceType",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                comment: "Fatura yönü (0: Satış-Giden / Outgoing, 1: Alış-Gelen / Incoming).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<decimal>(
                name: "InvoiceDiscountRate",
                schema: "finance",
                table: "invoices",
                type: "numeric(5,2)",
                nullable: true,
                comment: "Fatura altı (genel) iskonto oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "InvoiceDiscountAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Fatura altı (genel) iskonto tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "InvoiceDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Fatura düzenlenme tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "IncotermsCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true,
                comment: "İhracat teslim şekli kodu (örn. EXW, FOB, CIF, DDP).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Belge klasör kimliği (shared.folders.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,6)",
                nullable: false,
                comment: "TRY karşılığı döviz kuru (TRY faturalarda 1).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Evrensel tekil tanımlama numarası (ETTN / UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DueDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Fatura vade tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DocumentType",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                comment: "Resmi e-belge türü (0: Kağıt-Belgesiz / None, 1: E-Fatura / EInvoice, 2: E-Arşiv / EArchive).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "DocumentSeriesId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Kullanılan belge serisi kimliği (company_settings.document_series.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Belge numarası (gidenlerde seri + yıl + sıra; gelenlerde satıcının numarası).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Satır ve dip toplam iskonto tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "finance",
                table: "invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Liste sorguları için cari unvan anlık görüntüsü.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "İlgili cari kimliği (customers.customers.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "invoices",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Fatura para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                comment: "Belge kategori kimliği (shared.categories.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "WithholdingRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: true,
                comment: "Tevkifat oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "WithholdingCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "GİB KDV tevkifat kodu (system.withholding_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "WithholdingAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Hesaplanan KDV tevkifat tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: true,
                comment: "Satır bazlı depo ezme (override) kimliği (inventory.warehouses.Id); NULL ise başlık deposu kullanılır.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: false,
                comment: "Satır KDV oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<string>(
                name: "VatExemptionReason",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "KDV istisna açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "VatExemptionCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "GİB KDV istisna kodu (system.vat_exemption_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "VatAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Hesaplanan satır KDV tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,4)",
                nullable: false,
                comment: "Birim fiyat (KDV hariç).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Ölçü birimi kodu (system.unit_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,4)",
                nullable: false,
                comment: "Miktar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: true,
                comment: "Varsa bağlı ERP ürün kimliği (inventory.products.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProductCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Satır anlık ürün kodu (SKU).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Satır açıklaması/notu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "NetAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "İskontolar düşülmüş KDV matrahı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "LineTotal",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "KDV dahil satır toplam tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "finance",
                table: "invoice_lines",
                type: "integer",
                nullable: false,
                comment: "Fatura içindeki satır sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                comment: "Bağlı fatura kimliği (finance.invoices.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "InvoiceDiscountShare",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Fatura altı genel iskontodan bu satıra düşen pay.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "GrossAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "İskonto öncesi brüt satır tutarı (Quantity * UnitPrice).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: false,
                comment: "Efektif satır iskonto oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Toplam satır iskonto tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Mal/hizmet açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "CustomsCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true,
                comment: "İhracat satırları için GTİP kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(12)",
                oldMaxLength: 12,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Satır anlık ürün barkodu.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,2)",
                nullable: false,
                comment: "TRY karşılığı tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<short>(
                name: "TransactionType",
                schema: "finance",
                table: "financial_transactions",
                type: "smallint",
                nullable: false,
                comment: "İşlem türü (1: Tahsilat / Collection, 2: Ödeme / Payment, 3: Virman / Transfer, 4: Gelir / Income, 5: Gider / Expense, 6: Ters Kayıt / Reversal, 7: Çek-Senet Tahsili / CheckCollection, 8: Çek-Senet Ödemesi / CheckPayment).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<DateTime>(
                name: "TransactionDate",
                schema: "finance",
                table: "financial_transactions",
                type: "timestamp with time zone",
                nullable: false,
                comment: "İşlem tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid[]",
                nullable: false,
                comment: "Etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).",
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReversedAtUtc",
                schema: "finance",
                table: "financial_transactions",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Ters kayıt oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalTransactionId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Bu işlemi iptal eden ters işlem kimliği.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalOfTransactionId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Ters işlem ise iptal ettiği orijinal işlem kimliği.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "PaymentChannel",
                schema: "finance",
                table: "financial_transactions",
                type: "smallint",
                nullable: false,
                comment: "Ödeme kanalı (0: Nakit / Cash, 1: Havale-EFT / BankTransfer, 2: Kredi Kartı-POS / CreditCardPos, 3: Yemek Kartı / MealCard, 4: Çek / Check, 5: Senet / PromissoryNote).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<bool>(
                name: "IsReversed",
                schema: "finance",
                table: "financial_transactions",
                type: "boolean",
                nullable: false,
                comment: "İşlemin ters kayıtla iptal edilip edilmediği.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<int>(
                name: "InstallmentCount",
                schema: "finance",
                table: "financial_transactions",
                type: "integer",
                nullable: true,
                comment: "Kredi kartı taksit sayısı.",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Klasör kimliği (shared.folders.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ExternalReference",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                comment: "Banka/cihaz/dış sistem referans numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,6)",
                nullable: false,
                comment: "TRY karşılığı döviz kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Dekont/makbuz/işlem numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "İşlem açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Cari tahsilat/ödemesinde ilgili cari kimliği (customers.customers.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Ana hesap para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "financial_transactions",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "CounterExchangeRate",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,6)",
                nullable: true,
                comment: "Karşı hesap TRY kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CounterCurrency",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true,
                comment: "Karşı hesap para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CounterAmount",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,2)",
                nullable: true,
                comment: "Dövizler arası virmanda karşı hesaba geçen tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CounterAccountId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Virman işlemlerinde karşı finansal hesap kimliği (finance.financial_accounts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                comment: "Gelir/gider/işlem kategorisi (shared.categories.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ApprovalCode",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                comment: "POS banka provizyon/onay kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Ana hesap para birimindeki işlem tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                comment: "POS işlemlerinde edinici banka/kuruluş kimliği.",
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                comment: "Ana finansal hesap kimliği (finance.financial_accounts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "TerminalSlotIndex",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: true,
                comment: "Aynı banka altındaki fiziksel/sanal POS terminal sıra numarası.",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "SettlementDays",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: true,
                comment: "POS/yemek kartı valör (bloke çözüm) süresi (gün).",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "SettlementAccountId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: true,
                comment: "POS/yemek kartı blokelerinin çözüleceği bağlı ana banka hesabı (finance.financial_accounts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "OpeningBalance",
                schema: "finance",
                table: "financial_accounts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Hesap açılış bakiyesi.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Hesap adı (örn. Merkez TL Kasa, Garanti POS).",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "finance",
                table: "financial_accounts",
                type: "boolean",
                nullable: false,
                comment: "Hesabın aktif/işleme açık olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Hesap açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CurrentBalance",
                schema: "finance",
                table: "financial_accounts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Hareketlerle güncellenen anlık hesap bakiyesi.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "financial_accounts",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyBankAccountId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: true,
                comment: "İlişkili şirket banka IBAN kartı (company_settings.bank_accounts.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "CommissionRate",
                schema: "finance",
                table: "financial_accounts",
                type: "numeric(5,2)",
                nullable: true,
                comment: "Varsayılan POS/yemek kartı komisyon oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Opsiyonel şirket içi hesap kodu (şirket içinde benzersiz).",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BankCode",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Banka/yemek kartı kodu (system.banks.Code referansı).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                comment: "POS üye işyeri edinici (acquirer) kimliği.",
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "AccountType",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: false,
                comment: "Hesap türü (0: Kasa / Cash, 1: Banka / Bank, 2: POS / Pos, 3: Kredi Kartı / CreditCard, 4: Yemek Kartı / MealCard).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "drivers",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "finance",
                table: "drivers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Sürücü iletişim telefonu.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "finance",
                table: "drivers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Sürücü soyadı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "finance",
                table: "drivers",
                type: "boolean",
                nullable: false,
                comment: "Sürücünün aktif/seçilebilir olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "IdNumber",
                schema: "finance",
                table: "drivers",
                type: "character varying(11)",
                maxLength: 11,
                nullable: false,
                comment: "Sürücü T.C. kimlik numarası (şirket içinde benzersiz).",
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                schema: "finance",
                table: "drivers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Sürücü adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "drivers",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "drivers",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "Çıkış yapılacak varsayılan depo kimliği (inventory.warehouses.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "VehiclePlate",
                schema: "finance",
                table: "despatches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Çekici / araç plaka numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TrailerPlate",
                schema: "finance",
                table: "despatches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Varsa dorse / römork plaka numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "despatches",
                type: "uuid[]",
                nullable: false,
                comment: "Belge etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).",
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "finance",
                table: "despatches",
                type: "integer",
                nullable: false,
                comment: "İrsaliye durumu (0: Taslak / Draft, 1: Kesildi-Sevk Edildi / Issued).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ShipmentDate",
                schema: "finance",
                table: "despatches",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Fiili sevk tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxOffice",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki vergi dairesi adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                comment: "Belge anlık görüntüsündeki taraf VKN/TCKN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyPkAlias",
                schema: "finance",
                table: "despatches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Belge gönderiminde kullanılan GİB posta kutusu (PK) etiketi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyPhone",
                schema: "finance",
                table: "despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Belge anlık görüntüsündeki telefon numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyName",
                schema: "finance",
                table: "despatches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Belge anlık görüntüsündeki taraf resmi unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyEmail",
                schema: "finance",
                table: "despatches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Belge anlık görüntüsündeki e-posta adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyDistrict",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki ilçe adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyCountry",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki ülke adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyCity",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Belge anlık görüntüsündeki il adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PartyAddressLine",
                schema: "finance",
                table: "despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Belge anlık görüntüsündeki açık adres.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "despatches",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                comment: "İrsaliye notları.",
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "İrsaliye faturalaştırıldıysa bağlı fatura kimliği (finance.invoices.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "Belge klasör kimliği (shared.folders.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "E-İrsaliye evrensel tekil tanımlama numarası (ETTN).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DriverSurname",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Sürücü soyadı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DriverName",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Sürücü adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DriverIdNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true,
                comment: "Sürücü T.C. kimlik numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "İrsaliye belge numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DespatchDate",
                schema: "finance",
                table: "despatches",
                type: "timestamp with time zone",
                nullable: false,
                comment: "İrsaliye düzenlenme tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryPostalCode",
                schema: "finance",
                table: "despatches",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Teslimat posta kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryDistrict",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Teslimat ilçesi.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryCity",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Teslimat ili.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DeliveryBranchId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "Teslimat yapılan cari şube kimliği (customers.customer_branches.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryAddressLine",
                schema: "finance",
                table: "despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Teslimat açık adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "finance",
                table: "despatches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Liste sorguları için alıcı unvan anlık görüntüsü.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "Alıcı cari kimliği (customers.customers.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                comment: "Belge kategori kimliği (shared.categories.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CarrierTaxNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true,
                comment: "Taşıyıcı firma VKN/TCKN numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CarrierName",
                schema: "finance",
                table: "despatches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                comment: "Taşıyıcı firma unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CarrierDistrict",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Taşıyıcı firma ilçesi.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CarrierCity",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Taşıyıcı firma ili.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: true,
                comment: "Satır bazlı çıkış deposu ezmesi (inventory.warehouses.Id); NULL ise başlık deposu.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                schema: "finance",
                table: "despatch_lines",
                type: "numeric(18,4)",
                nullable: true,
                comment: "Opsiyonel bilgi amaçlı birim fiyat.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Ölçü birimi kodu (system.unit_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "finance",
                table: "despatch_lines",
                type: "numeric(18,4)",
                nullable: false,
                comment: "Sevk miktarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: true,
                comment: "Bağlı ERP ürün kimliği (inventory.products.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProductCode",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Ürün kodu (SKU) anlık görüntüsü.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "finance",
                table: "despatch_lines",
                type: "integer",
                nullable: false,
                comment: "İrsaliye içindeki satır sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "DespatchId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                comment: "Bağlı irsaliye kimliği (finance.despatches.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Sevk edilen mal açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Ürün barkodu anlık görüntüsü.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "numeric(18,2)",
                nullable: false,
                comment: "İşlem kurundan TRY karşılığı tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<short>(
                name: "SourceType",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "smallint",
                nullable: false,
                comment: "Kaynak işlem türü (1: Açılış / OpeningBalance, 2: Fatura / Invoice, 3: Fatura İptal / InvoiceCancellation, 4: Tahsilat / Collection, 5: Ödeme / Payment, 6: Ters Kayıt / TransactionReversal, 7: Alınan Çek / CheckReceived, 8: Verilen Çek / CheckIssued, 9: Ciro / CheckEndorsed, 10: Karşılıksız / CheckBounced, 11: Çek İptal / CheckCancelled, 12: Satış Fişi / SalesReceipt, 13: Alış Fişi / PurchaseReceipt, 14: Satış İade Fişi / SalesReturnReceipt, 15: Alış İade Fişi / PurchaseReturnReceipt, 16: Fiş İptal / ReceiptCancellation, 17: Fiş Faturaya Dönüştü / ReceiptConvertedToInvoice).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: true,
                comment: "Kaynak belge/işlem kimliği (çift kayıt önleme benzersizlik anahtarı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalOfId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: true,
                comment: "Ters kayıt ise iptal ettiği orijinal cari hareket kimliği (finance.customer_ledger_entries.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsOfficial",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                comment: "Resmi belge hareketi olup olmadığı (true: fatura/resmi, false: faturasız ticari/perakende fiş).",
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "numeric(18,6)",
                nullable: false,
                comment: "TRY karşılığı döviz kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EntryDate",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Cari hareket tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "İlgili belge numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "Direction",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "smallint",
                nullable: false,
                comment: "Hareket yönü (1: Borç / Debit, 2: Alacak / Credit).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Hareket açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                comment: "Cari kimliği (customers.customers.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Hareket para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Hareket para birimindeki tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "finance",
                table: "customer_balances",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "DebitTotal",
                schema: "finance",
                table: "customer_balances",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Toplam borç tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                comment: "Cari kimliği (customers.customers.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "customer_balances",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<decimal>(
                name: "CreditTotal",
                schema: "finance",
                table: "customer_balances",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Toplam alacak tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "Balance",
                schema: "finance",
                table: "customer_balances",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Net cari bakiye (DebitTotal - CreditTotal; pozitif ise cari bize borçlu).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                comment: "Stok çıkışı/girişi yapılacak varsayılan depo (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "VatTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Toplam KDV tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "Total",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Genel toplam tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid[]",
                nullable: false,
                comment: "Etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).",
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]");

            migrationBuilder.AlterColumn<decimal>(
                name: "SubTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "İskonto öncesi ara toplam.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<short>(
                name: "Status",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                comment: "Fiş durumu (0: Taslak / Draft, 1: Kesinleştirildi / Posted, 2: İptal Edildi / Cancelled).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<decimal>(
                name: "RoundingAmount",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Yuvarlama farkı tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReferenceReceiptId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                comment: "İade fişlerinde referans verilen asıl fiş kimliği (finance.commercial_receipts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "ReceiptType",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                comment: "Fiş türü (1: Satış / Sales, 2: Alış / Purchase, 3: Satış İade / SalesReturn, 4: Alış İade / PurchaseReturn).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<string>(
                name: "ReceiptNumber",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                comment: "Otomatik numaralı fiş kodu (örn. SF-2026-000001, PSF-2026-000001).",
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceiptDiscountRate",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(9,4)",
                nullable: true,
                comment: "Fiş altı genel iskonto oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(9,4)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceiptDiscountAmount",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Fiş altı genel iskonto tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReceiptDate",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Fiş tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<short>(
                name: "PriceMode",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                comment: "Fiyat giriş modu (0: KDV Hariç / VatExcluded, 1: KDV Dahil / VatIncluded).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Fişin kesinleştirildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "PaymentStatus",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                comment: "Ödeme durumu (0: Ödenmedi / Unpaid, 1: Kısmi Ödendi / PartiallyPaid, 2: Ödendi / Paid).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<decimal>(
                name: "PayableTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Ödenecek net tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "PaidAmount",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Fişe bağlı toplam tahsilat/ödeme tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                comment: "Fiş notları.",
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "IssueTime",
                schema: "finance",
                table: "commercial_receipts",
                type: "time without time zone",
                nullable: true,
                comment: "Fiş düzenlenme saati (Türkiye yerel saati).",
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                comment: "Klasör kimliği (shared.folders.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ExternalDocumentNumber",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                comment: "Harici YN ÖKC / el terminali / matbu fiş numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,6)",
                nullable: false,
                comment: "TRY karşılığı döviz kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DueDate",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Vadeli fişlerde vade tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Toplam iskonto tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                comment: "Cari adı anlık görüntüsü.",
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                comment: "İlgili cari kimliği (customers.customers.Id); perakende anonim satışta NULL olabilir.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "ConvertedInvoiceId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                comment: "Faturaya dönüştürüldüyse bağlı resmi fatura kimliği (finance.invoices.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ConvertedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Faturaya dönüştürüldüğü zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<short>(
                name: "Channel",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                comment: "Satış kanalı (1: Ticari / Trade, 2: Perakende POS / RetailPos).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                comment: "Kategori kimliği (shared.categories.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CancelledAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Fişin iptal edildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CancellationReason",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "İptal gerekçesi.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Year",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "integer",
                nullable: false,
                comment: "Sayacın ait olduğu takvim yılı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                comment: "Fiş numara ön eki (örn. SF, AF, SIF, AIF, PSF, PIF).",
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16);

            migrationBuilder.AlterColumn<long>(
                name: "LastValue",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "bigint",
                nullable: false,
                comment: "En son üretilen sıra numarası.",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                comment: "Oluşan finansal işlem kimliği (finance.financial_transactions.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "TenderedAmount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,2)",
                nullable: true,
                comment: "Nakit ödemede müşterinin verdiği brüt tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReceiptId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                comment: "Bağlı ticari fiş kimliği (finance.commercial_receipts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<short>(
                name: "PaymentChannel",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "smallint",
                nullable: false,
                comment: "Ödeme kanalı (0: Nakit / Cash, 1: Havale-EFT / BankTransfer, 2: Kredi Kartı-POS / CreditCardPos, 3: Yemek Kartı / MealCard, 4: Çek / Check, 5: Senet / PromissoryNote).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PaidAtUtc",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Ödeme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<int>(
                name: "InstallmentCount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "integer",
                nullable: true,
                comment: "Taksit sayısı.",
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ExternalReference",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                comment: "Harici ödeme/cihaz referans numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,6)",
                nullable: false,
                comment: "TRY karşılığı döviz kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "ChangeAmount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Nakit ödemede müşteriye verilen para üstü.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "ApprovalCode",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                comment: "POS onay/provizyon kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Fişe uygulanan net ödeme tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                comment: "POS edinici banka/kuruluş kimliği.",
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                comment: "Ödemenin işlendiği finansal hesap kimliği (finance.financial_accounts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: true,
                comment: "Satır bazlı depo ezmesi (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(5,2)",
                nullable: false,
                comment: "KDV oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Hesaplanan KDV tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,4)",
                nullable: false,
                comment: "Girilen fiyat moduna göre birim fiyat.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Ölçü birimi kodu (system.unit_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReceiptId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                comment: "Bağlı ticari fiş kimliği (finance.commercial_receipts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceiptDiscountShare",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Fiş altı genel iskontodan bu satıra düşen pay.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,4)",
                nullable: false,
                comment: "Miktar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: true,
                comment: "Bağlı ürün kimliği (inventory.products.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ProductCode",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Ürün kodu (SKU) anlık görüntüsü.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Satır notu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "NetAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "KDV hariç net matrah tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "LineTotal",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "KDV dahil satır toplam tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "integer",
                nullable: false,
                comment: "Fiş içindeki satır sırası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<decimal>(
                name: "GrossAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "İskonto öncesi brüt satır tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountRate",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(5,2)",
                nullable: false,
                comment: "Efektif satır iskonto oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Satır iskonto tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Ürün/hizmet açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Ürün barkodu anlık görüntüsü.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "check_notes",
                type: "numeric(18,2)",
                nullable: false,
                comment: "TRY karşılığı tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<short>(
                name: "Status",
                schema: "finance",
                table: "check_notes",
                type: "smallint",
                nullable: false,
                comment: "Evrak durumu (1: Portföyde / InPortfolio, 2: Bankaya Tahsile Verildi / DepositedToBank, 3: Tahsil Edildi / Collected, 4: Ciro Edildi / Endorsed, 5: Ödendi / Paid, 6: Karşılıksız / Bounced, 7: İade Edildi / Returned, 8: İptal Edildi / Cancelled).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<Guid>(
                name: "SettlementTransactionId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: true,
                comment: "Tahsil veya ödeme anında oluşan finansal işlem kimliği (finance.financial_transactions.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PortfolioNumber",
                schema: "finance",
                table: "check_notes",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Şirket içi portföy takip numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "check_notes",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Evrak notları.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "Kind",
                schema: "finance",
                table: "check_notes",
                type: "smallint",
                nullable: false,
                comment: "Evrak türü (1: Çek / Check, 2: Senet / PromissoryNote).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<DateTime>(
                name: "IssueDate",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Düzenlenme (keşide) tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "check_notes",
                type: "numeric(18,6)",
                nullable: false,
                comment: "TRY karşılığı döviz kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AlterColumn<Guid>(
                name: "EndorsedToCustomerId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: true,
                comment: "Ciro edildiyse devredilen cari kimliği (customers.customers.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DueDate",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Vade tarihi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "DrawerName",
                schema: "finance",
                table: "check_notes",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                comment: "Keşideci (borçlu) adı veya unvanı.",
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "check_notes",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Çek/senet üzerindeki seri/evrak numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<short>(
                name: "Direction",
                schema: "finance",
                table: "check_notes",
                type: "smallint",
                nullable: false,
                comment: "Yön (1: Alınan-Müşteri / Received, 2: Verilen-Kendi / Issued).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                comment: "Evrakın alındığı veya verildiği cari kimliği (customers.customers.Id referansı).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "check_notes",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "BranchName",
                schema: "finance",
                table: "check_notes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Şube adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BankName",
                schema: "finance",
                table: "check_notes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Banka adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BankCode",
                schema: "finance",
                table: "check_notes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Çekin ait olduğu banka kodu (system.banks.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "BankAccountId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: true,
                comment: "Tahsile/ödemeye bağlı şirket banka hesabı (finance.financial_accounts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "check_notes",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Evrak tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: true,
                comment: "Oluşan finansal işlem kimliği (finance.financial_transactions.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "ToStatus",
                schema: "finance",
                table: "check_note_histories",
                type: "smallint",
                nullable: false,
                comment: "Yeni durum (1: Portföyde, 2: Bankada, 3: Tahsil Edildi, 4: Ciro Edildi, 5: Ödendi, 6: Karşılıksız, 7: İade, 8: İptal).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "check_note_histories",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Geçiş notu/açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "FromStatus",
                schema: "finance",
                table: "check_note_histories",
                type: "smallint",
                nullable: true,
                comment: "Önceki durum (1: Portföyde, 2: Bankada, 3: Tahsil Edildi, 4: Ciro Edildi, 5: Ödendi, 6: Karşılıksız, 7: İade, 8: İptal).",
                oldClrType: typeof(short),
                oldType: "smallint",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "EventDate",
                schema: "finance",
                table: "check_note_histories",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Durum değişikliği tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "check_note_histories",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CounterpartyCustomerId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: true,
                comment: "İşleme konu karşı cari kimliği (ciro/iade vb.).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CheckNoteId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                comment: "Bağlı çek/senet kimliği (finance.check_notes.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: true,
                comment: "İşleme konu finansal hesap kimliği (finance.financial_accounts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,2)",
                nullable: false,
                comment: "TRY karşılığı tutar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                comment: "Bağlı finansal işlem kimliği (finance.financial_transactions.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalOfMovementId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: true,
                comment: "Ters hareket ise iptal ettiği orijinal hareket kimliği.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "MovementDate",
                schema: "finance",
                table: "account_movements",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Hareket tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,6)",
                nullable: false,
                comment: "TRY karşılığı döviz kuru.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "account_movements",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "İlgili dekont/belge numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<short>(
                name: "Direction",
                schema: "finance",
                table: "account_movements",
                type: "smallint",
                nullable: false,
                comment: "Hareket yönü (1: Giriş / In, 2: Çıkış / Out).",
                oldClrType: typeof(short),
                oldType: "smallint");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "account_movements",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Hareket açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "account_movements",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Para birimi ISO 4217 kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "account_movements",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "BalanceAfter",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Bu hareket sonrası hesabın yürüyen bakiyesi.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,2)",
                nullable: false,
                comment: "Hesap para birimindeki hareket tutarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                comment: "Finansal hesap kimliği (finance.financial_accounts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON COLUMN finance.commercial_receipt_lines.\"Discounts\" IS NULL;");
            migrationBuilder.Sql("COMMENT ON COLUMN finance.invoice_lines.\"Discounts\" IS NULL;");
            migrationBuilder.Sql("COMMENT ON COLUMN finance.invoices.\"DespatchReferences\" IS NULL;");
            migrationBuilder.Sql("COMMENT ON SCHEMA finance IS NULL;");
            migrationBuilder.AlterTable(
                name: "vehicles",
                schema: "finance",
                oldComment: "E-İrsaliye sevkiyatlarında kullanılan araç ve dorse/römork plaka tanımları.");

            migrationBuilder.AlterTable(
                name: "supplier_products",
                schema: "finance",
                oldComment: "Gelen e-faturalardaki tedarikçi ürün kodu/açıklaması ile ERP ürün kartı arasındaki öğrenilmiş eşleştirme tablosu.");

            migrationBuilder.AlterTable(
                name: "payment_allocations",
                schema: "finance",
                oldComment: "Tahsilat ve ödeme işlemlerinin faturalarla eşleştirilmesi (fatura kapama / mahsup) tablosu.");

            migrationBuilder.AlterTable(
                name: "outbox_messages",
                schema: "finance",
                oldComment: "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar.");

            migrationBuilder.AlterTable(
                name: "invoices",
                schema: "finance",
                oldComment: "Resmi satış ve alış faturaları (e-Fatura, e-Arşiv ve kağıt fatura) başlık tablosu; tutarlar, vergiler, ödeme durumu ve taraf anlık görüntüsünü tutar.");

            migrationBuilder.AlterTable(
                name: "invoice_lines",
                schema: "finance",
                oldComment: "Fatura satır kalemleri; ürün/hizmet, miktar, birim fiyat, iskonto, KDV, istisna, tevkifat ve GTİP bilgilerini içerir.");

            migrationBuilder.AlterTable(
                name: "financial_transactions",
                schema: "finance",
                oldComment: "Kasa/banka/POS tahsilat, ödeme, virman, gelir/gider, çek tahsil/ödeme ve ters kayıt işlemleri başlık tablosu.");

            migrationBuilder.AlterTable(
                name: "financial_accounts",
                schema: "finance",
                oldComment: "Şirketin nakit kasa, banka, POS, kredi kartı ve yemek kartı hesap tanımları ve anlık bakiyeleri.");

            migrationBuilder.AlterTable(
                name: "drivers",
                schema: "finance",
                oldComment: "E-İrsaliye sevkiyatlarında hızlı seçim için tanımlı sürücü kartları.");

            migrationBuilder.AlterTable(
                name: "despatches",
                schema: "finance",
                oldComment: "Giden sevk irsaliyeleri (e-İrsaliye); teslimat adresi, taşıyıcı/sürücü/araç bilgileri ve faturalandırma bağlantısını tutar.");

            migrationBuilder.AlterTable(
                name: "despatch_lines",
                schema: "finance",
                oldComment: "Sevk irsaliyesi ürün/miktar satırları.");

            migrationBuilder.AlterTable(
                name: "customer_ledger_entries",
                schema: "finance",
                oldComment: "Cari hesap ekstre/hareket defteri (resmi faturalar, gayriresmi ticari fişler, tahsilat, ödeme, çek/senet ve ters kayıtlar).");

            migrationBuilder.AlterTable(
                name: "customer_balances",
                schema: "finance",
                oldComment: "Cari x para birimi bazında anlık borç, alacak ve net bakiye özeti (eşzamanlılık için FOR UPDATE ile kilitlenir).");

            migrationBuilder.AlterTable(
                name: "commercial_receipts",
                schema: "finance",
                oldComment: "Resmi GİB faturası dışındaki alış/satış/iade ticari fişleri ve perakende hızlı satış (POS) fişleri başlık tablosu.");

            migrationBuilder.AlterTable(
                name: "commercial_receipt_sequences",
                schema: "finance",
                oldComment: "Ticari ve perakende fiş türleri için yıl ve ön ek bazlı atomik sıra numarası sayaç tablosu.");

            migrationBuilder.AlterTable(
                name: "commercial_receipt_payments",
                schema: "finance",
                oldComment: "Ticari/perakende fişe ait parçalı veya tekli ödemeler (nakit alınan/para üstü, POS provizyon bilgileriyle).");

            migrationBuilder.AlterTable(
                name: "commercial_receipt_lines",
                schema: "finance",
                oldComment: "Ticari ve perakende satış/alış fişi satır kalemleri.");

            migrationBuilder.AlterTable(
                name: "check_notes",
                schema: "finance",
                oldComment: "Alınan ve verilen çek/senet portföy kartları; vade, banka, keşideci ve güncel yaşam döngüsü durumunu tutar.");

            migrationBuilder.AlterTable(
                name: "check_note_histories",
                schema: "finance",
                oldComment: "Çek ve senetlerin tüm durum geçişlerinin (portföy, banka tahsil, ciro, karşılıksız, ödeme vb.) tarihçesi.");

            migrationBuilder.AlterTable(
                name: "account_movements",
                schema: "finance",
                oldComment: "Finansal hesap (kasa/banka/POS) bazlı append-only giriş-çıkış hareket defteri ve işlem sonrası yürüyen bakiye.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "vehicles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "PlateNumber",
                schema: "finance",
                table: "vehicles",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldComment: "Araç veya dorse plaka numarası (şirket içinde benzersiz).");

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                schema: "finance",
                table: "vehicles",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Araç türü (1: Araç/Çekici / Vehicle, 2: Dorse/Römork / Trailer).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "finance",
                table: "vehicles",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Kaydın aktif/seçilebilir olup olmadığı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "vehicles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "vehicles",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "SupplierTaxNumber",
                schema: "finance",
                table: "supplier_products",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldComment: "Tedarikçinin VKN veya TCKN numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "SupplierKey",
                schema: "finance",
                table: "supplier_products",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300,
                oldComment: "Tedarikçi faturasındaki ürün kodu/barkod/açıklamadan üretilen normalleştirilmiş eşleştirme anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Eşleşen ERP ürün kimliği (inventory.products.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "supplier_products",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı tahsilat/ödeme işlemi kimliği (finance.financial_transactions.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kapatılan fatura kimliği (finance.invoices.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "payment_allocations",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Mahsup para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "AllocatedAtUtc",
                schema: "finance",
                table: "payment_allocations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Eşleştirmenin yapıldığı zaman (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "AllocatedAmount",
                schema: "finance",
                table: "payment_allocations",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Faturaya mahsup edilen tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "payment_allocations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "RetryCount",
                schema: "finance",
                table: "outbox_messages",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Başarısız yayınlama deneme sayısı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi.");

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                schema: "finance",
                table: "outbox_messages",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldComment: "RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "OccurredOn",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockedUntil",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FailedOn",
                schema: "finance",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "finance",
                table: "outbox_messages",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Entegrasyon olayının tam .NET tip adı (AssemblyQualifiedName).");

            migrationBuilder.AlterColumn<string>(
                name: "Error",
                schema: "finance",
                table: "outbox_messages",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComment: "Son başarısız denemenin hata mesajı veya istisna detayı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "outbox_messages",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Outbox mesajının benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "WithholdingTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Toplam KDV tevkifat tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Stok hareketlerinde kullanılacak varsayılan depo kimliği (inventory.warehouses.Id referansı).");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Toplam hesaplanan KDV tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "TransportModeCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2)",
                oldMaxLength: 2,
                oldNullable: true,
                oldComment: "Taşıma modu kodu (örn. 1: Deniz, 3: Kara, 4: Hava).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Total",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Vergiler dahil genel fatura tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "invoices",
                type: "uuid[]",
                nullable: false,
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]",
                oldComment: "Belge etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");

            migrationBuilder.AlterColumn<decimal>(
                name: "SubTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "İskonto öncesi ara toplam (brüt tutar).");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fatura yaşam döngüsü durumu (0: Taslak / Draft, 1: Kesildi-Onaylandı / Issued, 2: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<int>(
                name: "Scenario",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "GİB fatura senaryosu (1: Temel / Basic, 2: Ticari / Commercial, 3: Yolcu Beraber / PassengerAccompanied, 4: İhracat / Export, 6: Kamu / Public, 7: E-Arşiv / EArchive).");

            migrationBuilder.AlterColumn<decimal>(
                name: "RoundingAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Yuvarlama farkı tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "ReturnInvoiceNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "İade faturasında referans verilen asıl fatura numarası.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReturnInvoiceDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "İade faturasında referans verilen asıl fatura tarihi.");

            migrationBuilder.AlterColumn<bool>(
                name: "ReplacesDespatch",
                schema: "finance",
                table: "invoices",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Faturanın irsaliye yerine geçip geçmediği.");

            migrationBuilder.AlterColumn<short>(
                name: "PaymentStatus",
                schema: "finance",
                table: "invoices",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldDefaultValue: (short)0,
                oldComment: "Ödeme durumu (0: Ödenmedi / Unpaid, 1: Kısmi Ödendi / PartiallyPaid, 2: Ödendi / Paid).");

            migrationBuilder.AlterColumn<string>(
                name: "PaymentNote",
                schema: "finance",
                table: "invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Ödeme açıklaması/koşulu.");

            migrationBuilder.AlterColumn<string>(
                name: "PaymentMeansCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(4)",
                oldMaxLength: 4,
                oldNullable: true,
                oldComment: "UN/ECE ödeme aracı kodu (örn. 30: Havale, 10: Nakit, 48: Kredi Kartı).");

            migrationBuilder.AlterColumn<string>(
                name: "PaymentIban",
                schema: "finance",
                table: "invoices",
                type: "character varying(34)",
                maxLength: 34,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(34)",
                oldMaxLength: 34,
                oldNullable: true,
                oldComment: "Faturada yazan ödeme IBAN numarası.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PaymentDueDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Ödeme vade tarihi (e-belge XML PaymentTerms).");

            migrationBuilder.AlterColumn<decimal>(
                name: "PayableTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Tevkifat düşüldükten sonra ödenecek net tutar.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxOffice",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki vergi dairesi adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki taraf VKN/TCKN numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyPkAlias",
                schema: "finance",
                table: "invoices",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Belge gönderiminde kullanılan GİB posta kutusu (PK) etiketi.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyPhone",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki telefon numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyName",
                schema: "finance",
                table: "invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki taraf resmi unvanı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyEmail",
                schema: "finance",
                table: "invoices",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki e-posta adresi.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyDistrict",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki ilçe adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyCountry",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki ülke adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyCity",
                schema: "finance",
                table: "invoices",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki il adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyAddressLine",
                schema: "finance",
                table: "invoices",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki açık adres.");

            migrationBuilder.AlterColumn<decimal>(
                name: "PaidAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Tahsis edilmiş toplam ödeme/tahsilat tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "OrderNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "İlişkili sipariş numarası.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "OrderDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "İlişkili sipariş tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "invoices",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true,
                oldComment: "Fatura notları.");

            migrationBuilder.AlterColumn<int>(
                name: "Kind",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fatura türü (1: Satış / Sale, 2: İade / Return, 3: Tevkifat / Withholding, 4: İstisna / Exception, 5: Özel Matrah / SpecialBase, 6: İhraç Kayıtlı / ExportRegistered).");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "IssueTime",
                schema: "finance",
                table: "invoices",
                type: "time without time zone",
                nullable: true,
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone",
                oldNullable: true,
                oldComment: "Fatura düzenlenme saati (Türkiye yerel saati).");

            migrationBuilder.AlterColumn<int>(
                name: "InvoiceType",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fatura yönü (0: Satış-Giden / Outgoing, 1: Alış-Gelen / Incoming).");

            migrationBuilder.AlterColumn<decimal>(
                name: "InvoiceDiscountRate",
                schema: "finance",
                table: "invoices",
                type: "numeric(5,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldNullable: true,
                oldComment: "Fatura altı (genel) iskonto oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "InvoiceDiscountAmount",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Fatura altı (genel) iskonto tutarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "InvoiceDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Fatura düzenlenme tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "IncotermsCode",
                schema: "finance",
                table: "invoices",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldNullable: true,
                oldComment: "İhracat teslim şekli kodu (örn. EXW, FOB, CIF, DDP).");

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Belge klasör kimliği (shared.folders.Id referansı).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldComment: "TRY karşılığı döviz kuru (TRY faturalarda 1).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Evrensel tekil tanımlama numarası (ETTN / UUID).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DueDate",
                schema: "finance",
                table: "invoices",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Fatura vade tarihi.");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentType",
                schema: "finance",
                table: "invoices",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Resmi e-belge türü (0: Kağıt-Belgesiz / None, 1: E-Fatura / EInvoice, 2: E-Arşiv / EArchive).");

            migrationBuilder.AlterColumn<Guid>(
                name: "DocumentSeriesId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kullanılan belge serisi kimliği (company_settings.document_series.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "invoices",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Belge numarası (gidenlerde seri + yıl + sıra; gelenlerde satıcının numarası).");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountTotal",
                schema: "finance",
                table: "invoices",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Satır ve dip toplam iskonto tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "finance",
                table: "invoices",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Liste sorguları için cari unvan anlık görüntüsü.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İlgili cari kimliği (customers.customers.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "invoices",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Fatura para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Belge kategori kimliği (shared.categories.Id referansı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "invoices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "WithholdingRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldNullable: true,
                oldComment: "Tevkifat oranı (%).");

            migrationBuilder.AlterColumn<string>(
                name: "WithholdingCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "GİB KDV tevkifat kodu (system.withholding_codes.Code).");

            migrationBuilder.AlterColumn<decimal>(
                name: "WithholdingAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Hesaplanan KDV tevkifat tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Satır bazlı depo ezme (override) kimliği (inventory.warehouses.Id); NULL ise başlık deposu kullanılır.");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldComment: "Satır KDV oranı (%).");

            migrationBuilder.AlterColumn<string>(
                name: "VatExemptionReason",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "KDV istisna açıklaması.");

            migrationBuilder.AlterColumn<string>(
                name: "VatExemptionCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "GİB KDV istisna kodu (system.vat_exemption_codes.Code).");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Hesaplanan satır KDV tutarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldComment: "Birim fiyat (KDV hariç).");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Ölçü birimi kodu (system.unit_codes.Code).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldComment: "Miktar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Varsa bağlı ERP ürün kimliği (inventory.products.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "ProductCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Satır anlık ürün kodu (SKU).");

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Satır açıklaması/notu.");

            migrationBuilder.AlterColumn<decimal>(
                name: "NetAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "İskontolar düşülmüş KDV matrahı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "LineTotal",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "KDV dahil satır toplam tutarı.");

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "finance",
                table: "invoice_lines",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fatura içindeki satır sırası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı fatura kimliği (finance.invoices.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "InvoiceDiscountShare",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Fatura altı genel iskontodan bu satıra düşen pay.");

            migrationBuilder.AlterColumn<decimal>(
                name: "GrossAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "İskonto öncesi brüt satır tutarı (Quantity * UnitPrice).");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountRate",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldComment: "Efektif satır iskonto oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountAmount",
                schema: "finance",
                table: "invoice_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Toplam satır iskonto tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Mal/hizmet açıklaması.");

            migrationBuilder.AlterColumn<string>(
                name: "CustomsCode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(12)",
                oldMaxLength: 12,
                oldNullable: true,
                oldComment: "İhracat satırları için GTİP kodu.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "invoice_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Satır anlık ürün barkodu.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "invoice_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "TRY karşılığı tutar.");

            migrationBuilder.AlterColumn<short>(
                name: "TransactionType",
                schema: "finance",
                table: "financial_transactions",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "İşlem türü (1: Tahsilat / Collection, 2: Ödeme / Payment, 3: Virman / Transfer, 4: Gelir / Income, 5: Gider / Expense, 6: Ters Kayıt / Reversal, 7: Çek-Senet Tahsili / CheckCollection, 8: Çek-Senet Ödemesi / CheckPayment).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "TransactionDate",
                schema: "finance",
                table: "financial_transactions",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "İşlem tarihi (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid[]",
                nullable: false,
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]",
                oldComment: "Etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReversedAtUtc",
                schema: "finance",
                table: "financial_transactions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Ters kayıt oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalTransactionId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Bu işlemi iptal eden ters işlem kimliği.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalOfTransactionId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Ters işlem ise iptal ettiği orijinal işlem kimliği.");

            migrationBuilder.AlterColumn<short>(
                name: "PaymentChannel",
                schema: "finance",
                table: "financial_transactions",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Ödeme kanalı (0: Nakit / Cash, 1: Havale-EFT / BankTransfer, 2: Kredi Kartı-POS / CreditCardPos, 3: Yemek Kartı / MealCard, 4: Çek / Check, 5: Senet / PromissoryNote).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsReversed",
                schema: "finance",
                table: "financial_transactions",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "İşlemin ters kayıtla iptal edilip edilmediği.");

            migrationBuilder.AlterColumn<int>(
                name: "InstallmentCount",
                schema: "finance",
                table: "financial_transactions",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Kredi kartı taksit sayısı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Klasör kimliği (shared.folders.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "ExternalReference",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true,
                oldComment: "Banka/cihaz/dış sistem referans numarası.");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldComment: "TRY karşılığı döviz kuru.");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Dekont/makbuz/işlem numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "İşlem açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Cari tahsilat/ödemesinde ilgili cari kimliği (customers.customers.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Ana hesap para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "financial_transactions",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "CounterExchangeRate",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,6)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldNullable: true,
                oldComment: "Karşı hesap TRY kuru.");

            migrationBuilder.AlterColumn<string>(
                name: "CounterCurrency",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldNullable: true,
                oldComment: "Karşı hesap para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<decimal>(
                name: "CounterAmount",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldNullable: true,
                oldComment: "Dövizler arası virmanda karşı hesaba geçen tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CounterAccountId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Virman işlemlerinde karşı finansal hesap kimliği (finance.financial_accounts.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Gelir/gider/işlem kategorisi (shared.categories.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "ApprovalCode",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true,
                oldComment: "POS banka provizyon/onay kodu.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "financial_transactions",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Ana hesap para birimindeki işlem tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "finance",
                table: "financial_transactions",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true,
                oldComment: "POS işlemlerinde edinici banka/kuruluş kimliği.");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ana finansal hesap kimliği (finance.financial_accounts.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "financial_transactions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "TerminalSlotIndex",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Aynı banka altındaki fiziksel/sanal POS terminal sıra numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "SettlementDays",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "POS/yemek kartı valör (bloke çözüm) süresi (gün).");

            migrationBuilder.AlterColumn<Guid>(
                name: "SettlementAccountId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "POS/yemek kartı blokelerinin çözüleceği bağlı ana banka hesabı (finance.financial_accounts.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "OpeningBalance",
                schema: "finance",
                table: "financial_accounts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Hesap açılış bakiyesi.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Hesap adı (örn. Merkez TL Kasa, Garanti POS).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "finance",
                table: "financial_accounts",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Hesabın aktif/işleme açık olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Hesap açıklaması.");

            migrationBuilder.AlterColumn<decimal>(
                name: "CurrentBalance",
                schema: "finance",
                table: "financial_accounts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Hareketlerle güncellenen anlık hesap bakiyesi.");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "financial_accounts",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyBankAccountId",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İlişkili şirket banka IBAN kartı (company_settings.bank_accounts.Id referansı).");

            migrationBuilder.AlterColumn<decimal>(
                name: "CommissionRate",
                schema: "finance",
                table: "financial_accounts",
                type: "numeric(5,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldNullable: true,
                oldComment: "Varsayılan POS/yemek kartı komisyon oranı (%).");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Opsiyonel şirket içi hesap kodu (şirket içinde benzersiz).");

            migrationBuilder.AlterColumn<string>(
                name: "BankCode",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Banka/yemek kartı kodu (system.banks.Code referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "finance",
                table: "financial_accounts",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true,
                oldComment: "POS üye işyeri edinici (acquirer) kimliği.");

            migrationBuilder.AlterColumn<int>(
                name: "AccountType",
                schema: "finance",
                table: "financial_accounts",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Hesap türü (0: Kasa / Cash, 1: Banka / Bank, 2: POS / Pos, 3: Kredi Kartı / CreditCard, 4: Yemek Kartı / MealCard).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "financial_accounts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "drivers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "finance",
                table: "drivers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Sürücü iletişim telefonu.");

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "finance",
                table: "drivers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Sürücü soyadı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "finance",
                table: "drivers",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Sürücünün aktif/seçilebilir olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "IdNumber",
                schema: "finance",
                table: "drivers",
                type: "character varying(11)",
                maxLength: 11,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldComment: "Sürücü T.C. kimlik numarası (şirket içinde benzersiz).");

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                schema: "finance",
                table: "drivers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Sürücü adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "drivers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "drivers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Çıkış yapılacak varsayılan depo kimliği (inventory.warehouses.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "VehiclePlate",
                schema: "finance",
                table: "despatches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Çekici / araç plaka numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "TrailerPlate",
                schema: "finance",
                table: "despatches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Varsa dorse / römork plaka numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "despatches",
                type: "uuid[]",
                nullable: false,
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]",
                oldComment: "Belge etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "finance",
                table: "despatches",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "İrsaliye durumu (0: Taslak / Draft, 1: Kesildi-Sevk Edildi / Issued).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ShipmentDate",
                schema: "finance",
                table: "despatches",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Fiili sevk tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxOffice",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki vergi dairesi adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyTaxNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki taraf VKN/TCKN numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyPkAlias",
                schema: "finance",
                table: "despatches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Belge gönderiminde kullanılan GİB posta kutusu (PK) etiketi.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyPhone",
                schema: "finance",
                table: "despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki telefon numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyName",
                schema: "finance",
                table: "despatches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki taraf resmi unvanı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyEmail",
                schema: "finance",
                table: "despatches",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki e-posta adresi.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyDistrict",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki ilçe adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyCountry",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki ülke adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyCity",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki il adı.");

            migrationBuilder.AlterColumn<string>(
                name: "PartyAddressLine",
                schema: "finance",
                table: "despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Belge anlık görüntüsündeki açık adres.");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "despatches",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true,
                oldComment: "İrsaliye notları.");

            migrationBuilder.AlterColumn<Guid>(
                name: "InvoiceId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İrsaliye faturalaştırıldıysa bağlı fatura kimliği (finance.invoices.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Belge klasör kimliği (shared.folders.Id referansı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Ettn",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "E-İrsaliye evrensel tekil tanımlama numarası (ETTN).");

            migrationBuilder.AlterColumn<string>(
                name: "DriverSurname",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Sürücü soyadı.");

            migrationBuilder.AlterColumn<string>(
                name: "DriverName",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Sürücü adı.");

            migrationBuilder.AlterColumn<string>(
                name: "DriverIdNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldNullable: true,
                oldComment: "Sürücü T.C. kimlik numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "İrsaliye belge numarası.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DespatchDate",
                schema: "finance",
                table: "despatches",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "İrsaliye düzenlenme tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryPostalCode",
                schema: "finance",
                table: "despatches",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Teslimat posta kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryDistrict",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Teslimat ilçesi.");

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryCity",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Teslimat ili.");

            migrationBuilder.AlterColumn<Guid>(
                name: "DeliveryBranchId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Teslimat yapılan cari şube kimliği (customers.customer_branches.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "DeliveryAddressLine",
                schema: "finance",
                table: "despatches",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Teslimat açık adresi.");

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "finance",
                table: "despatches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Liste sorguları için alıcı unvan anlık görüntüsü.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Alıcı cari kimliği (customers.customers.Id referansı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Belge kategori kimliği (shared.categories.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "CarrierTaxNumber",
                schema: "finance",
                table: "despatches",
                type: "character varying(11)",
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(11)",
                oldMaxLength: 11,
                oldNullable: true,
                oldComment: "Taşıyıcı firma VKN/TCKN numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "CarrierName",
                schema: "finance",
                table: "despatches",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldNullable: true,
                oldComment: "Taşıyıcı firma unvanı.");

            migrationBuilder.AlterColumn<string>(
                name: "CarrierDistrict",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Taşıyıcı firma ilçesi.");

            migrationBuilder.AlterColumn<string>(
                name: "CarrierCity",
                schema: "finance",
                table: "despatches",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Taşıyıcı firma ili.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "despatches",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Satır bazlı çıkış deposu ezmesi (inventory.warehouses.Id); NULL ise başlık deposu.");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                schema: "finance",
                table: "despatch_lines",
                type: "numeric(18,4)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldNullable: true,
                oldComment: "Opsiyonel bilgi amaçlı birim fiyat.");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Ölçü birimi kodu (system.unit_codes.Code).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "finance",
                table: "despatch_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldComment: "Sevk miktarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Bağlı ERP ürün kimliği (inventory.products.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "ProductCode",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Ürün kodu (SKU) anlık görüntüsü.");

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "finance",
                table: "despatch_lines",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "İrsaliye içindeki satır sırası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "DespatchId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı irsaliye kimliği (finance.despatches.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Sevk edilen mal açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "despatch_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Ürün barkodu anlık görüntüsü.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "despatch_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "İşlem kurundan TRY karşılığı tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<short>(
                name: "SourceType",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Kaynak işlem türü (1: Açılış / OpeningBalance, 2: Fatura / Invoice, 3: Fatura İptal / InvoiceCancellation, 4: Tahsilat / Collection, 5: Ödeme / Payment, 6: Ters Kayıt / TransactionReversal, 7: Alınan Çek / CheckReceived, 8: Verilen Çek / CheckIssued, 9: Ciro / CheckEndorsed, 10: Karşılıksız / CheckBounced, 11: Çek İptal / CheckCancelled, 12: Satış Fişi / SalesReceipt, 13: Alış Fişi / PurchaseReceipt, 14: Satış İade Fişi / SalesReturnReceipt, 15: Alış İade Fişi / PurchaseReturnReceipt, 16: Fiş İptal / ReceiptCancellation, 17: Fiş Faturaya Dönüştü / ReceiptConvertedToInvoice).");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kaynak belge/işlem kimliği (çift kayıt önleme benzersizlik anahtarı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalOfId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Ters kayıt ise iptal ettiği orijinal cari hareket kimliği (finance.customer_ledger_entries.Id).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsOfficial",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "boolean",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: true,
                oldComment: "Resmi belge hareketi olup olmadığı (true: fatura/resmi, false: faturasız ticari/perakende fiş).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldComment: "TRY karşılığı döviz kuru.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EntryDate",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Cari hareket tarihi (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "İlgili belge numarası.");

            migrationBuilder.AlterColumn<short>(
                name: "Direction",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Hareket yönü (1: Borç / Debit, 2: Alacak / Credit).");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Hareket açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Cari kimliği (customers.customers.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Hareket para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Hareket para birimindeki tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "customer_ledger_entries",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "finance",
                table: "customer_balances",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "DebitTotal",
                schema: "finance",
                table: "customer_balances",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Toplam borç tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Cari kimliği (customers.customers.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "customer_balances",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<decimal>(
                name: "CreditTotal",
                schema: "finance",
                table: "customer_balances",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Toplam alacak tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Balance",
                schema: "finance",
                table: "customer_balances",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Net cari bakiye (DebitTotal - CreditTotal; pozitif ise cari bize borçlu).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "customer_balances",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Stok çıkışı/girişi yapılacak varsayılan depo (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Toplam KDV tutarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Total",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Genel toplam tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<List<Guid>>(
                name: "TagIds",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid[]",
                nullable: false,
                oldClrType: typeof(List<Guid>),
                oldType: "uuid[]",
                oldComment: "Etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");

            migrationBuilder.AlterColumn<decimal>(
                name: "SubTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "İskonto öncesi ara toplam.");

            migrationBuilder.AlterColumn<short>(
                name: "Status",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Fiş durumu (0: Taslak / Draft, 1: Kesinleştirildi / Posted, 2: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<decimal>(
                name: "RoundingAmount",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Yuvarlama farkı tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReferenceReceiptId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İade fişlerinde referans verilen asıl fiş kimliği (finance.commercial_receipts.Id).");

            migrationBuilder.AlterColumn<short>(
                name: "ReceiptType",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Fiş türü (1: Satış / Sales, 2: Alış / Purchase, 3: Satış İade / SalesReturn, 4: Alış İade / PurchaseReturn).");

            migrationBuilder.AlterColumn<string>(
                name: "ReceiptNumber",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true,
                oldComment: "Otomatik numaralı fiş kodu (örn. SF-2026-000001, PSF-2026-000001).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceiptDiscountRate",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(9,4)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(9,4)",
                oldNullable: true,
                oldComment: "Fiş altı genel iskonto oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceiptDiscountAmount",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Fiş altı genel iskonto tutarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReceiptDate",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Fiş tarihi.");

            migrationBuilder.AlterColumn<short>(
                name: "PriceMode",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Fiyat giriş modu (0: KDV Hariç / VatExcluded, 1: KDV Dahil / VatIncluded).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Fişin kesinleştirildiği zaman (UTC).");

            migrationBuilder.AlterColumn<short>(
                name: "PaymentStatus",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Ödeme durumu (0: Ödenmedi / Unpaid, 1: Kısmi Ödendi / PartiallyPaid, 2: Ödendi / Paid).");

            migrationBuilder.AlterColumn<decimal>(
                name: "PayableTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Ödenecek net tutar.");

            migrationBuilder.AlterColumn<decimal>(
                name: "PaidAmount",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Fişe bağlı toplam tahsilat/ödeme tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true,
                oldComment: "Fiş notları.");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "IssueTime",
                schema: "finance",
                table: "commercial_receipts",
                type: "time without time zone",
                nullable: true,
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone",
                oldNullable: true,
                oldComment: "Fiş düzenlenme saati (Türkiye yerel saati).");

            migrationBuilder.AlterColumn<Guid>(
                name: "FolderId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Klasör kimliği (shared.folders.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "ExternalDocumentNumber",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true,
                oldComment: "Harici YN ÖKC / el terminali / matbu fiş numarası.");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldComment: "TRY karşılığı döviz kuru.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DueDate",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Vadeli fişlerde vade tarihi.");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountTotal",
                schema: "finance",
                table: "commercial_receipts",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Toplam iskonto tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "CustomerName",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true,
                oldComment: "Cari adı anlık görüntüsü.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İlgili cari kimliği (customers.customers.Id); perakende anonim satışta NULL olabilir.");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ConvertedInvoiceId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Faturaya dönüştürüldüyse bağlı resmi fatura kimliği (finance.invoices.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ConvertedAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Faturaya dönüştürüldüğü zaman (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<short>(
                name: "Channel",
                schema: "finance",
                table: "commercial_receipts",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Satış kanalı (1: Ticari / Trade, 2: Perakende POS / RetailPos).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kategori kimliği (shared.categories.Id referansı).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CancelledAtUtc",
                schema: "finance",
                table: "commercial_receipts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Fişin iptal edildiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "CancellationReason",
                schema: "finance",
                table: "commercial_receipts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "İptal gerekçesi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "Year",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Sayacın ait olduğu takvim yılı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldComment: "Fiş numara ön eki (örn. SF, AF, SIF, AIF, PSF, PIF).");

            migrationBuilder.AlterColumn<long>(
                name: "LastValue",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "En son üretilen sıra numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipt_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Oluşan finansal işlem kimliği (finance.financial_transactions.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "TenderedAmount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldNullable: true,
                oldComment: "Nakit ödemede müşterinin verdiği brüt tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReceiptId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı ticari fiş kimliği (finance.commercial_receipts.Id).");

            migrationBuilder.AlterColumn<short>(
                name: "PaymentChannel",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Ödeme kanalı (0: Nakit / Cash, 1: Havale-EFT / BankTransfer, 2: Kredi Kartı-POS / CreditCardPos, 3: Yemek Kartı / MealCard, 4: Çek / Check, 5: Senet / PromissoryNote).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PaidAtUtc",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Ödeme zamanı (UTC).");

            migrationBuilder.AlterColumn<int>(
                name: "InstallmentCount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true,
                oldComment: "Taksit sayısı.");

            migrationBuilder.AlterColumn<string>(
                name: "ExternalReference",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true,
                oldComment: "Harici ödeme/cihaz referans numarası.");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldComment: "TRY karşılığı döviz kuru.");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "ChangeAmount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Nakit ödemede müşteriye verilen para üstü.");

            migrationBuilder.AlterColumn<string>(
                name: "ApprovalCode",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32,
                oldNullable: true,
                oldComment: "POS onay/provizyon kodu.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Fişe uygulanan net ödeme tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "AcquirerId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true,
                oldComment: "POS edinici banka/kuruluş kimliği.");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ödemenin işlendiği finansal hesap kimliği (finance.financial_accounts.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipt_payments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Satır bazlı depo ezmesi (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatRate",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldComment: "KDV oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "VatAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Hesaplanan KDV tutarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldComment: "Girilen fiyat moduna göre birim fiyat.");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Ölçü birimi kodu (system.unit_codes.Code).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReceiptId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı ticari fiş kimliği (finance.commercial_receipts.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceiptDiscountShare",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Fiş altı genel iskontodan bu satıra düşen pay.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldComment: "Miktar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Bağlı ürün kimliği (inventory.products.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "ProductCode",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Ürün kodu (SKU) anlık görüntüsü.");

            migrationBuilder.AlterColumn<string>(
                name: "Note",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Satır notu.");

            migrationBuilder.AlterColumn<decimal>(
                name: "NetAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "KDV hariç net matrah tutarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "LineTotal",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "KDV dahil satır toplam tutarı.");

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fiş içindeki satır sırası.");

            migrationBuilder.AlterColumn<decimal>(
                name: "GrossAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "İskonto öncesi brüt satır tutarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountRate",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldComment: "Efektif satır iskonto oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountAmount",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Satır iskonto tutarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Ürün/hizmet açıklaması.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Ürün barkodu anlık görüntüsü.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "commercial_receipt_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAtUtc",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "check_notes",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "TRY karşılığı tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<short>(
                name: "Status",
                schema: "finance",
                table: "check_notes",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Evrak durumu (1: Portföyde / InPortfolio, 2: Bankaya Tahsile Verildi / DepositedToBank, 3: Tahsil Edildi / Collected, 4: Ciro Edildi / Endorsed, 5: Ödendi / Paid, 6: Karşılıksız / Bounced, 7: İade Edildi / Returned, 8: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<Guid>(
                name: "SettlementTransactionId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Tahsil veya ödeme anında oluşan finansal işlem kimliği (finance.financial_transactions.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "PortfolioNumber",
                schema: "finance",
                table: "check_notes",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Şirket içi portföy takip numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "check_notes",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Evrak notları.");

            migrationBuilder.AlterColumn<short>(
                name: "Kind",
                schema: "finance",
                table: "check_notes",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Evrak türü (1: Çek / Check, 2: Senet / PromissoryNote).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "IssueDate",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Düzenlenme (keşide) tarihi.");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "check_notes",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldComment: "TRY karşılığı döviz kuru.");

            migrationBuilder.AlterColumn<Guid>(
                name: "EndorsedToCustomerId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Ciro edildiyse devredilen cari kimliği (customers.customers.Id referansı).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DueDate",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Vade tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "DrawerName",
                schema: "finance",
                table: "check_notes",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true,
                oldComment: "Keşideci (borçlu) adı veya unvanı.");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "check_notes",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Çek/senet üzerindeki seri/evrak numarası.");

            migrationBuilder.AlterColumn<short>(
                name: "Direction",
                schema: "finance",
                table: "check_notes",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Yön (1: Alınan-Müşteri / Received, 2: Verilen-Kendi / Issued).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Evrakın alındığı veya verildiği cari kimliği (customers.customers.Id referansı).");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "check_notes",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "check_notes",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "BranchName",
                schema: "finance",
                table: "check_notes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Şube adı.");

            migrationBuilder.AlterColumn<string>(
                name: "BankName",
                schema: "finance",
                table: "check_notes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Banka adı.");

            migrationBuilder.AlterColumn<string>(
                name: "BankCode",
                schema: "finance",
                table: "check_notes",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Çekin ait olduğu banka kodu (system.banks.Code).");

            migrationBuilder.AlterColumn<Guid>(
                name: "BankAccountId",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Tahsile/ödemeye bağlı şirket banka hesabı (finance.financial_accounts.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "check_notes",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Evrak tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "check_notes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Oluşan finansal işlem kimliği (finance.financial_transactions.Id).");

            migrationBuilder.AlterColumn<short>(
                name: "ToStatus",
                schema: "finance",
                table: "check_note_histories",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Yeni durum (1: Portföyde, 2: Bankada, 3: Tahsil Edildi, 4: Ciro Edildi, 5: Ödendi, 6: Karşılıksız, 7: İade, 8: İptal).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "finance",
                table: "check_note_histories",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Geçiş notu/açıklaması.");

            migrationBuilder.AlterColumn<short>(
                name: "FromStatus",
                schema: "finance",
                table: "check_note_histories",
                type: "smallint",
                nullable: true,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldNullable: true,
                oldComment: "Önceki durum (1: Portföyde, 2: Bankada, 3: Tahsil Edildi, 4: Ciro Edildi, 5: Ödendi, 6: Karşılıksız, 7: İade, 8: İptal).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EventDate",
                schema: "finance",
                table: "check_note_histories",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Durum değişikliği tarihi (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "check_note_histories",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CounterpartyCustomerId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İşleme konu karşı cari kimliği (ciro/iade vb.).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CheckNoteId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı çek/senet kimliği (finance.check_notes.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "İşleme konu finansal hesap kimliği (finance.financial_accounts.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "check_note_histories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "TryAmount",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "TRY karşılığı tutar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı finansal işlem kimliği (finance.financial_transactions.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReversalOfMovementId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Ters hareket ise iptal ettiği orijinal hareket kimliği.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "MovementDate",
                schema: "finance",
                table: "account_movements",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Hareket tarihi (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ExchangeRate",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,6)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldComment: "TRY karşılığı döviz kuru.");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentNumber",
                schema: "finance",
                table: "account_movements",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "İlgili dekont/belge numarası.");

            migrationBuilder.AlterColumn<short>(
                name: "Direction",
                schema: "finance",
                table: "account_movements",
                type: "smallint",
                nullable: false,
                oldClrType: typeof(short),
                oldType: "smallint",
                oldComment: "Hareket yönü (1: Giriş / In, 2: Çıkış / Out).");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "finance",
                table: "account_movements",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Hareket açıklaması.");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "finance",
                table: "account_movements",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Para birimi ISO 4217 kodu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAtUtc",
                schema: "finance",
                table: "account_movements",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "BalanceAfter",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Bu hareket sonrası hesabın yürüyen bakiyesi.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                schema: "finance",
                table: "account_movements",
                type: "numeric(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldComment: "Hesap para birimindeki hareket tutarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "AccountId",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Finansal hesap kimliği (finance.financial_accounts.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "finance",
                table: "account_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
