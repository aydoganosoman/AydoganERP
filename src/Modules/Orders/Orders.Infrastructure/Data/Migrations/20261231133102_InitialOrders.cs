using System;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orders.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "orders");

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "orders",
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
                name: "order_document_links",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı."),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Bağlı sipariş kimliği (orders.orders.Id)."),
                    OrderNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Sipariş belge numarası (denormalize)."),
                    OrderDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Sipariş belge tarihi (denormalize)."),
                    OrderLineId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Bağlı sipariş satır kimliği (orders.order_lines.Id)."),
                    TargetDocumentType = table.Column<int>(type: "integer", nullable: false, comment: "Hedef belge türü (0: İrsaliye, 1: Fatura)."),
                    TargetDocumentId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Hedef irsaliye veya fatura belge kimliği."),
                    TargetDocumentNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Hedef belge numarası (opsiyonel)."),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "Hedef belgeye aktarılan miktar."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_document_links", x => x.Id);
                },
                comment: "Sipariş satırları ile oluşturulan irsaliye ve fatura belgeleri arasındaki izlenebilirlik bağlantıları.");

            migrationBuilder.CreateTable(
                name: "orders",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı."),
                    DocumentNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Şirket içinde benzersiz sipariş belge numarası."),
                    Direction = table.Column<int>(type: "integer", nullable: false, comment: "Sipariş yönü (0: Satış / Alınan Sipariş, 1: Alış / Verilen Sipariş)."),
                    Status = table.Column<int>(type: "integer", nullable: false, comment: "Sipariş durumu (0: Taslak, 1: Onay Bekliyor, 2: Onaylandı, 3: Reddedildi, 4: Kısmen Karşılandı, 5: Tamamlandı, 6: İptal, 7: Kapatıldı)."),
                    OrderDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Sipariş düzenleme tarihi."),
                    ExpectedDeliveryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Tahmini teslim veya sevk tarihi."),
                    SourceQuoteId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Dönüştürüldüğü kaynak teklif kimliği (orders.quotes.Id)."),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Kayıtlı cari kimliği (serbest müşteride NULL)."),
                    ProspectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Kayıtlı cari olmadığında girilen serbest müşteri adı."),
                    ProspectTaxNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true, comment: "Serbest müşteri vergi veya T.C. kimlik numarası."),
                    ProspectPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, comment: "Serbest müşteri iletişim telefonu."),
                    ProspectEmail = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Serbest müşteri e-posta adresi."),
                    ProspectAddress = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Serbest müşteri adresi."),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, comment: "Sipariş para birimi ISO 4217 kodu."),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false, comment: "Sipariş tarihindeki döviz kuru."),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Sevk veya mal kabul yapılacak varsayılan depo kimliği."),
                    ReserveStockOnApproval = table.Column<bool>(type: "boolean", nullable: false, comment: "Onaylandığında otomatik stok rezervasyonu yapılıp yapılmayacağı."),
                    IsStockReserved = table.Column<bool>(type: "boolean", nullable: false, comment: "Sipariş için aktif stok rezervasyonu bulunup bulunmadığı."),
                    SourceChannel = table.Column<int>(type: "integer", nullable: false, comment: "Kaynak kanal (0: Manuel, 1: Teklif Dönüşümü, 2: Trendyol, 3: Hepsiburada, 4: Shopify, 5: WooCommerce, 6: N11, 7: API)."),
                    ExternalOrderId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Harici kanal/pazaryeri sipariş benzersiz kimliği."),
                    ExternalOrderNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Harici kanal/pazaryeri sipariş numarası."),
                    IntegrationConnectionId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Harici entegrasyon bağlantı tanımı kimliği."),
                    CargoCompany = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Taşıyıcı kargo firması adı."),
                    CargoTrackingNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Kargo takip numarası."),
                    ShippingAddress = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Teslimat adresi."),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, comment: "Siparişe ilişkin genel notlar."),
                    SubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "İskonto ve KDV hariç satır ara toplamı."),
                    DiscountTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Toplam iskonto tutarı."),
                    VatTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Toplam KDV tutarı."),
                    GrandTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "İskonto düşülmüş, KDV dahil genel toplam."),
                    ApprovalRequestId = table.Column<Guid>(type: "uuid", nullable: true, comment: "İlişkili merkezi onay talebi kimliği (approvals.approval_requests.Id)."),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Onaylandığı zaman (UTC)."),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Onaylayan kullanıcı kimliği."),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Onay red gerekçesi."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orders", x => x.Id);
                },
                comment: "Alınan ve verilen sipariş belgeleri; manuel giriş, teklif dönüşümü veya e-ticaret pazaryeri kanallarından oluşturulabilir.");

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "orders",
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
                name: "quotes",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı."),
                    DocumentNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Şirket içinde benzersiz teklif belge numarası."),
                    Direction = table.Column<int>(type: "integer", nullable: false, comment: "Belge yönü (0: Satış / Verilen Teklif, 1: Alış / Alınan Teklif)."),
                    Status = table.Column<int>(type: "integer", nullable: false, comment: "Teklif durumu (0: Taslak, 1: Onay Bekliyor, 2: Onaylandı, 3: Reddedildi, 4: Gönderildi, 5: Müşteri Kabul Etti, 6: Müşteri Reddetti, 7: Siparişe Dönüştürüldü, 8: Süresi Doldu, 9: İptal)."),
                    RevisionNo = table.Column<int>(type: "integer", nullable: false, defaultValue: 1, comment: "Teklif revizyon numarası (varsayılan 1)."),
                    QuoteDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Teklif düzenleme tarihi."),
                    ValidUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Teklifin geçerlilik bitiş tarihi (opsiyonel)."),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Kayıtlı cari kimliği (serbest müşteri tekliflerinde NULL)."),
                    ProspectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, comment: "Kayıtlı cari olmadığında girilen serbest müşteri/firma adı."),
                    ProspectTaxNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true, comment: "Serbest müşteri vergi veya T.C. kimlik numarası."),
                    ProspectPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, comment: "Serbest müşteri iletişim telefonu."),
                    ProspectEmail = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, comment: "Serbest müşteri e-posta adresi."),
                    ProspectAddress = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Serbest müşteri adresi."),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, comment: "Belge para birimi ISO 4217 kodu (örn. TRY, USD, EUR)."),
                    ExchangeRate = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false, comment: "Belge tarihindeki döviz kuru."),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, comment: "Teklife ilişkin genel açıklama veya şartlar."),
                    SubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "İskonto ve KDV hariç satır ara toplamı."),
                    DiscountTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Toplam iskonto tutarı."),
                    VatTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Toplam KDV tutarı."),
                    GrandTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "İskonto düşülmüş, KDV dahil genel toplam."),
                    ApprovalRequestId = table.Column<Guid>(type: "uuid", nullable: true, comment: "İlişkili merkezi onay talebi kimliği (approvals.approval_requests.Id)."),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Onaylandığı zaman (UTC)."),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Onaylayan kullanıcı kimliği."),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, comment: "Onay red gerekçesi."),
                    ConvertedOrderId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Siparişe dönüştürüldüğünde oluşan sipariş kimliği."),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Kaydın oluşturulma zamanı (UTC)."),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true, comment: "Kaydın son güncellenme zamanı (UTC).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quotes", x => x.Id);
                },
                comment: "Alınan ve verilen teklif belgeleri; kayıtlı cari veya serbest müşteri/aday bilgisiyle oluşturulabilir ve onay sonrası siparişe dönüştürülür.");

            migrationBuilder.CreateTable(
                name: "order_lines",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı."),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Bağlı sipariş kimliği (orders.orders.Id)."),
                    LineNumber = table.Column<int>(type: "integer", nullable: false, comment: "1 tabanlı satır sıra numarası."),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Envanter ürün kimliği (katalog dışı serbest kalemlerde NULL)."),
                    ProductCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Ürün veya stok kodu."),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false, comment: "Satır ürün/hizmet açıklaması."),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, comment: "Ölçü birimi kodu (varsayılan C62 - Adet)."),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "Sipariş edilen miktar."),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "KDV ve iskonto hariç birim fiyat."),
                    DiscountRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, comment: "Satır iskonto yüzdesi (0-100)."),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, comment: "Satır KDV oranı yüzdesi (0-100)."),
                    LineSubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Miktar × birim fiyat ara toplamı."),
                    LineDiscountAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Satır iskonto tutarı."),
                    LineVatAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Satır KDV tutarı."),
                    LineTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "İskonto düşülmüş, KDV dahil satır toplamı."),
                    DespatchedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "İrsaliye ile sevk edilmiş toplam miktar."),
                    InvoicedQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "Faturaya aktarılmış toplam miktar.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_order_lines_orders_OrderId",
                        column: x => x.OrderId,
                        principalSchema: "orders",
                        principalTable: "orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Sipariş belgelerine ait satırlar; sevk edilen ve faturalanan miktarları izler.");

            migrationBuilder.CreateTable(
                name: "quote_lines",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kaydın benzersiz kimliği (UUID)."),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı."),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı."),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Şube/işyeri kimliği — şube bazlı PostgreSQL RLS izolasyon anahtarı."),
                    QuoteId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Bağlı teklif kimliği (orders.quotes.Id)."),
                    LineNumber = table.Column<int>(type: "integer", nullable: false, comment: "1 tabanlı satır sıra numarası."),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Envanter ürün kimliği (katalog dışı serbest kalemlerde NULL)."),
                    ProductCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, comment: "Ürün veya stok kodu."),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false, comment: "Satır ürün/hizmet açıklaması."),
                    UnitCode = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, comment: "Ölçü birimi kodu (varsayılan C62 - Adet)."),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "Teklif edilen miktar."),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false, comment: "KDV ve iskonto hariç birim fiyat."),
                    DiscountRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, comment: "Satır iskonto yüzdesi (0-100)."),
                    VatRate = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false, comment: "Satır KDV oranı yüzdesi (0-100)."),
                    LineSubTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Miktar × birim fiyat ara toplamı."),
                    LineDiscountAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Satır iskonto tutarı."),
                    LineVatAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "Satır KDV tutarı."),
                    LineTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, comment: "İskonto düşülmüş, KDV dahil satır toplamı.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quote_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quote_lines_quotes_QuoteId",
                        column: x => x.QuoteId,
                        principalSchema: "orders",
                        principalTable: "quotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Teklif belgelerine ait ürün veya serbest kalem satırları.");

            migrationBuilder.CreateIndex(
                name: "IX_inbox_messages_ProcessedOn",
                schema: "orders",
                table: "inbox_messages",
                column: "ProcessedOn");

            migrationBuilder.CreateIndex(
                name: "IX_order_document_links_CompanyId_OrderId",
                schema: "orders",
                table: "order_document_links",
                columns: new[] { "CompanyId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_order_document_links_CompanyId_TargetDocumentType_TargetDoc~",
                schema: "orders",
                table: "order_document_links",
                columns: new[] { "CompanyId", "TargetDocumentType", "TargetDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_order_document_links_TenantId_CompanyId_BranchId_Id",
                schema: "orders",
                table: "order_document_links",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_order_lines_OrderId_LineNumber",
                schema: "orders",
                table: "order_lines",
                columns: new[] { "OrderId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_lines_TenantId_CompanyId_BranchId_Id",
                schema: "orders",
                table: "order_lines",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_CompanyId_CustomerId",
                schema: "orders",
                table: "orders",
                columns: new[] { "CompanyId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_CompanyId_Direction_Status_OrderDate",
                schema: "orders",
                table: "orders",
                columns: new[] { "CompanyId", "Direction", "Status", "OrderDate" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_CompanyId_DocumentNumber",
                schema: "orders",
                table: "orders",
                columns: new[] { "CompanyId", "DocumentNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_CompanyId_SourceChannel_ExternalOrderId",
                schema: "orders",
                table: "orders",
                columns: new[] { "CompanyId", "SourceChannel", "ExternalOrderId" },
                unique: true,
                filter: "\"ExternalOrderId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_orders_TenantId_CompanyId_BranchId_Id",
                schema: "orders",
                table: "orders",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_OccurredOn",
                schema: "orders",
                table: "outbox_messages",
                column: "OccurredOn",
                filter: "\"ProcessedOn\" IS NULL AND \"FailedOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_ProcessedOn",
                schema: "orders",
                table: "outbox_messages",
                column: "ProcessedOn",
                filter: "\"ProcessedOn\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_quote_lines_QuoteId_LineNumber",
                schema: "orders",
                table: "quote_lines",
                columns: new[] { "QuoteId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quote_lines_TenantId_CompanyId_BranchId_Id",
                schema: "orders",
                table: "quote_lines",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_quotes_CompanyId_CustomerId",
                schema: "orders",
                table: "quotes",
                columns: new[] { "CompanyId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_quotes_CompanyId_Direction_Status_QuoteDate",
                schema: "orders",
                table: "quotes",
                columns: new[] { "CompanyId", "Direction", "Status", "QuoteDate" });

            migrationBuilder.CreateIndex(
                name: "IX_quotes_CompanyId_DocumentNumber",
                schema: "orders",
                table: "quotes",
                columns: new[] { "CompanyId", "DocumentNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_quotes_TenantId_CompanyId_BranchId_Id",
                schema: "orders",
                table: "quotes",
                columns: new[] { "TenantId", "CompanyId", "BranchId", "Id" });

            migrationBuilder.EnableBranchRls("orders", "quotes");
            migrationBuilder.EnableBranchRls("orders", "quote_lines");
            migrationBuilder.EnableBranchRls("orders", "orders");
            migrationBuilder.EnableBranchRls("orders", "order_lines");
            migrationBuilder.EnableBranchRls("orders", "order_document_links");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "order_document_links",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "order_lines",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "quote_lines",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "orders",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "quotes",
                schema: "orders");
        }
    }
}
