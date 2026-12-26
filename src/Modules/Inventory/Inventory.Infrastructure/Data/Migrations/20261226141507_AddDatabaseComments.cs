using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "COMMENT ON SCHEMA inventory IS 'Ürün/hizmet kartları, çoklu birim, barkod, depo/lokasyon, lot/SKT, seri numarası, stok fişleri, sayım, rezervasyon ve stok hareket defteri.';"
            );
            migrationBuilder.AlterTable(
                name: "warehouses",
                schema: "inventory",
                comment: "Şirketin fiziksel veya sanal depo/mağaza tanımları.");

            migrationBuilder.AlterTable(
                name: "warehouse_stocks",
                schema: "inventory",
                comment: "Depo x ürün bazında anlık stok bakiyesi, rezervasyon, yoldaki transfer, kritik stok eşikleri ve hareketli ağırlıklı ortalama maliyet.");

            migrationBuilder.AlterTable(
                name: "warehouse_locations",
                schema: "inventory",
                comment: "Depo içi hiyerarşik raf, koridor, bölge ve göz (lokasyon) tanımları.");

            migrationBuilder.AlterTable(
                name: "stock_vouchers",
                schema: "inventory",
                comment: "Çok satırlı stok fişleri (giriş, çıkış, depolar arası 1/2 adımlı transfer, sayım/düzeltme ve açılış fişi).");

            migrationBuilder.AlterTable(
                name: "stock_voucher_sequences",
                schema: "inventory",
                comment: "Stok fiş türleri için yıl ve ön ek bazlı atomik sıra numarası sayaç tablosu.");

            migrationBuilder.AlterTable(
                name: "stock_voucher_lines",
                schema: "inventory",
                comment: "Stok fişi satırları; ürün, miktar, maliyet, lokasyon, lot/SKT ve seri numaralarını taşır.");

            migrationBuilder.AlterTable(
                name: "stock_reservations",
                schema: "inventory",
                comment: "Sipariş/teklif/iş emri için depo stoklarını geçici olarak ayıran rezervasyon kayıtları.");

            migrationBuilder.AlterTable(
                name: "stock_movements",
                schema: "inventory",
                comment: "Sadece ekleme (append-only) prensibiyle tutulan resmi stok hareket defteri; tüm giriş, çıkış, iade, transfer ve düzeltmelerin denetim izidir.");

            migrationBuilder.AlterTable(
                name: "stock_lots",
                schema: "inventory",
                comment: "Lot/parti bazlı stok bakiyeleri; üretim tarihi, son kullanma tarihi (SKT), karantina ve FEFO/FIFO tahsisi için kullanılır.");

            migrationBuilder.AlterTable(
                name: "stock_documents",
                schema: "inventory",
                comment: "Finance modülünden Outbox/Inbox üzerinden gelen fatura, irsaliye ve ticari fişlerin stok modülündeki idempotent işlenme kaydı.");

            migrationBuilder.AlterTable(
                name: "stock_counts",
                schema: "inventory",
                comment: "Depo fiili sayım oturumları; onaylandığında farklar için otomatik düzeltme fişi (SAYIM) oluşturulur.");

            migrationBuilder.AlterTable(
                name: "stock_count_lines",
                schema: "inventory",
                comment: "Stok sayım satırları; sistem bakiye snapshot'ı, sayılan miktar ve birim maliyeti tutar.");

            migrationBuilder.AlterTable(
                name: "serial_inventories",
                schema: "inventory",
                comment: "Seri numarası takipli ürünlerin tekil bazda depo, lokasyon, lot ve yaşam döngüsü durumu tablosu.");

            migrationBuilder.AlterTable(
                name: "products",
                schema: "inventory",
                comment: "Stok/ürün ve hizmet kartları ana tablosu; fiyat, KDV, birim, izlenebilirlik (lot/seri) ve tüm depoların toplam özet stok miktarını tutar.");

            migrationBuilder.AlterTable(
                name: "product_units",
                schema: "inventory",
                comment: "Ürünün alternatif ölçü birimleri ve ana birime göre çevrim katsayıları (örn. Koli = 12 Adet).");

            migrationBuilder.AlterTable(
                name: "product_images",
                schema: "inventory",
                comment: "Ürün görsellerinin üst verileri (gerçek dosya MinIO/S3 nesne depolamada saklanır).");

            migrationBuilder.AlterTable(
                name: "product_barcodes",
                schema: "inventory",
                comment: "Ürüne ve/veya alternatif birimine tanımlı barkodlar (EAN-13, Code128, QR vb.; şirket içinde benzersiz).");

            migrationBuilder.AlterTable(
                name: "outbox_messages",
                schema: "inventory",
                comment: "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar.");

            migrationBuilder.AlterTable(
                name: "inbox_messages",
                schema: "inventory",
                comment: "Idempotent Inbox tablosu; tüketilen RabbitMQ entegrasyon mesajlarının aynı tüketici tarafından tekrar işlenmesini engeller.");

            migrationBuilder.AlterTable(
                name: "barcode_sequences",
                schema: "inventory",
                comment: "Otomatik iç barkod üretimi için semboloji ve önek bazlı sıra numarası sayaç tablosu.");

            migrationBuilder.AlterColumn<bool>(
                name: "UseLocations",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: false,
                comment: "Bu depoda raf/koridor/göz (lokasyon) takibinin aktif olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "warehouses",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                schema: "inventory",
                table: "warehouses",
                type: "integer",
                nullable: false,
                comment: "Depo türü (0: Standart / Standard, 1: Mağaza / Store, 2: Transit / Transit, 3: Sanal / Virtual, 4: Konsinye / Consignment).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Depo posta kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Depo iletişim telefonu.",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Depo veya mağaza adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "ManagerName",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "Depo sorumlusu adı soyadı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: false,
                comment: "Belgede depo seçilmediğinde kullanılan varsayılan depo olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: false,
                comment: "Deponun aktif/işleme açık olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "District",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Deponun bulunduğu ilçe adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Depo açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "warehouses",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                comment: "Şirket içinde benzersiz depo kodu (örn. MERKEZ).",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "City",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Deponun bulunduğu il adı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "AllowNegativeStock",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: true,
                comment: "Şirket negatif stok politikasını ezen depo bazlı izin (NULL ise şirket varsayılanı uygulanır).",
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Depo açık adresi.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                comment: "Depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReservedQuantity",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Aktif rezervasyonlarla ayrılmış stok miktarı (kullanılabilir = OnHand - Reserved).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                comment: "Ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "OnHandQuantity",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Depodaki fiili eldeki stok miktarı (ana birim).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "MinStockLevel",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                comment: "Kritik/minimum stok uyarı eşiği.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "MaxStockLevel",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                comment: "Maksimum stok seviyesi eşiği.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "InTransitInQuantity",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "2 adımlı transferlerle bu depoya doğru yolda olan (henüz teslim alınmamış) miktar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "AverageUnitCost",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                comment: "Hareketli ağırlıklı ortalama birim maliyet.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                comment: "Bağlı depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "warehouse_locations",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                schema: "inventory",
                table: "warehouse_locations",
                type: "integer",
                nullable: false,
                comment: "Lokasyon türü (0: Standart / Standard, 1: Mal Kabul / Receiving, 2: Sevkiyat / Shipping, 3: Karantina / Quarantine, 4: Hazırlık / Staging, 5: Hasarlı / Damaged).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ParentLocationId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: true,
                comment: "Hiyerarşideki üst lokasyon kimliği (inventory.warehouse_locations.Id); NULL ise kök.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "inventory",
                table: "warehouse_locations",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Lokasyon adı/açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<bool>(
                name: "IsPickable",
                schema: "inventory",
                table: "warehouse_locations",
                type: "boolean",
                nullable: false,
                comment: "Sipariş/sevkiyat toplamasında bu lokasyondan ürün çekilip çekilemeyeceği.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "inventory",
                table: "warehouse_locations",
                type: "boolean",
                nullable: false,
                comment: "Lokasyonun aktif olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "warehouse_locations",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "inventory",
                table: "warehouse_locations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Depo içinde benzersiz lokasyon kodu (örn. A-01-R2).",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "inventory",
                table: "warehouse_locations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                comment: "El terminali taraması için opsiyonel lokasyon barkodu.",
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                comment: "Ana/kaynak depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "VoucherType",
                schema: "inventory",
                table: "stock_vouchers",
                type: "integer",
                nullable: false,
                comment: "Fiş türü (0: Giriş / Receipt, 1: Çıkış / Issue, 2: Transfer / Transfer, 3: Düzeltme / Adjustment, 4: Açılış / Opening).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "VoucherNumber",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Otomatik numaralı fiş kodu (örn. GMY-2026-000001, TRF-2026-000001).",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<DateTime>(
                name: "VoucherDate",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Fiş belge tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TargetWarehouseId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: true,
                comment: "Transfer fişlerinde hedef depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_vouchers",
                type: "integer",
                nullable: false,
                comment: "Fiş durumu (0: Taslak / Draft, 1: Yolda / InTransit, 2: İşlendi / Posted, 3: İptal Edildi / Cancelled).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceDocument",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Harici veya ilişkili belge numarası referansı.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReasonCode",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Düzeltme/hareket neden kodu (örn. SAYIM, FIRE, HASAR).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Fişin stok defterine kesin işlendiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Fiş açıklaması/notları.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "DispatchedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: true,
                comment: "2 adımlı transferde kaynak depodan sevk zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CancelledAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Fişin iptal edildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CancellationReason",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "İptal gerekçesi.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "AutoReceive",
                schema: "inventory",
                table: "stock_vouchers",
                type: "boolean",
                nullable: false,
                comment: "Transferin tek adımda otomatik teslim alınıp alınmayacağı (false ise 2 adımlı InTransit akışı).",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Year",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "integer",
                nullable: false,
                comment: "Sayacın ait olduğu takvim yılı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Fiş numara ön eki (örn. GMY, CMY, TRF, DUZ, ACL).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<long>(
                name: "LastValue",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "bigint",
                nullable: false,
                comment: "En son üretilen sıra numarası.",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                comment: "Satır birim maliyeti.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Hareket birimi kodu (system.unit_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TargetLocationId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: true,
                comment: "Transferde hedef lokasyon kimliği (inventory.warehouse_locations.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "StockVoucherId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                comment: "Bağlı stok fişi kimliği (inventory.stock_vouchers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumbers",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "jsonb",
                nullable: false,
                comment: "Seri takipli ürünlerde işlenen seri numaraları listesi (JSONB dizi).",
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceivedQuantity",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                comment: "2 adımlı transferde hedef depoda teslim alınan miktar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Fiş satır miktarı (belirtilen birim cinsinden).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                comment: "Ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Satır notu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LotNumber",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true,
                comment: "Lot takipli ürünlerde parti/lot numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: true,
                comment: "Kaynak/işlem lokasyon kimliği (inventory.warehouse_locations.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "integer",
                nullable: false,
                comment: "Fiş içindeki sıra numarası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpiryDate",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "date",
                nullable: true,
                comment: "Lot takipli ürünlerde son kullanma tarihi (SKT).",
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                comment: "Rezerve edilen depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_reservations",
                type: "integer",
                nullable: false,
                comment: "Rezervasyon durumu (0: Aktif / Active, 1: Tüketildi / Consumed, 2: Serbest Bırakıldı / Released, 3: Süresi Doldu / Expired).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ResolvedAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Tüketilme, serbest bırakılma veya süre dolum zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceType",
                schema: "inventory",
                table: "stock_reservations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true,
                comment: "Kaynak belge tipi (örn. Order, Quotation).",
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceNumber",
                schema: "inventory",
                table: "stock_reservations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Kaynak belgenin okunabilir numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ReferenceId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: true,
                comment: "Kaynak belgenin kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "inventory",
                table: "stock_reservations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Rezerve edilen miktar (ana birim).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                comment: "Rezerve edilen ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_reservations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Rezervasyon notu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Rezervasyonun otomatik düşeceği son geçerlilik zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                comment: "Hareketin gerçekleştiği depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "VoucherId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                comment: "Stok fişinden kaynaklandıysa fiş kimliği (inventory.stock_vouchers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitQuantity",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                comment: "Belge satırındaki orijinal birim miktarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                comment: "Hareket birim maliyeti.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Belge satırında kullanılan birim kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "SourceType",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                comment: "Kaynağın türü (örn. Invoice, Despatch, CommercialReceipt, Voucher).",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                comment: "Kaynak belgenin benzersiz kimliği (çift stok kaydını önlemek için tekillik anahtarında kullanılır).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumber",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Seri takipli üründe ilgili seri numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceDocument",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Fatura, irsaliye veya fiş belge numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReasonCode",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "Varsa neden kodu (örn. SAYIM, FIRE).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Ana birim cinsinden işaretli miktar (+ giriş, - çıkış).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                comment: "Ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Hareket açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "MovementType",
                schema: "inventory",
                table: "stock_movements",
                type: "integer",
                nullable: false,
                comment: "Hareket türü (0: Alış / Purchase, 1: Satış / Sale, 2: Müşteriden İade / ReturnFromCustomer, 3: Tedarikçiye İade / ReturnToSupplier, 4: Düzeltme / Adjustment, 5: Transfer / Transfer, 6: Açılış / Opening).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "MovedAt",
                schema: "inventory",
                table: "stock_movements",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Hareketin geçerli olduğu tarih/saat (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "LotId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                comment: "Lot takipli ürünlerde parti kimliği (inventory.stock_lots.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                comment: "Lokasyon takipli depolarda raf/göz kimliği (inventory.warehouse_locations.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CounterWarehouseId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                comment: "Transfer hareketlerinde karşı depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "BalanceAfter",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                comment: "Bu hareket sonrası ilgili depodaki ürün bakiyesi.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                comment: "Lotun bulunduğu depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_lots",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_lots",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                comment: "Lotun birim giriş maliyeti.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReservedQuantity",
                schema: "inventory",
                table: "stock_lots",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Lottan rezerve edilmiş miktar.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                comment: "Ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "OnHandQuantity",
                schema: "inventory",
                table: "stock_lots",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Lottaki fiili stok miktarı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_lots",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Lot ile ilgili ek notlar.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ManufactureDate",
                schema: "inventory",
                table: "stock_lots",
                type: "date",
                nullable: true,
                comment: "Üretim tarihi.",
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LotNumber",
                schema: "inventory",
                table: "stock_lots",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                comment: "Depo ve ürün bazında benzersiz lot/parti numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60);

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: true,
                comment: "Lotun bulunduğu lokasyon kimliği (inventory.warehouse_locations.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsQuarantined",
                schema: "inventory",
                table: "stock_lots",
                type: "boolean",
                nullable: false,
                comment: "Lotun karantinada (çıkışa kapalı) olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpiryDate",
                schema: "inventory",
                table: "stock_lots",
                type: "date",
                nullable: true,
                comment: "Son kullanma tarihi (SKT); FEFO önceliklendirmesinde kullanılır.",
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_lots",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Warnings",
                schema: "inventory",
                table: "stock_documents",
                type: "jsonb",
                nullable: false,
                comment: "İşleme sırasında oluşan uyarılar (örn. negatif stok uyarısı; JSONB).",
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_documents",
                type: "integer",
                nullable: false,
                comment: "Stok işleme durumu (0: İşlendi / Posted, 1: Mahsup Ediliyor / SettingOff, 2: İptal Edildi / Cancelled, 3: İrsaliyelerle Karşılandı / CoveredByDespatches).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "SourceType",
                schema: "inventory",
                table: "stock_documents",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Kaynak belge tipi (örn. Invoice, Despatch, CommercialReceipt).",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                comment: "Finance modülündeki kaynak belgenin kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Reference",
                schema: "inventory",
                table: "stock_documents",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Kaynak belgenin numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "MovementType",
                schema: "inventory",
                table: "stock_documents",
                type: "integer",
                nullable: false,
                comment: "Uygulanan stok hareket türü (0: Alış / Purchase, 1: Satış / Sale, 2: Müşteriden İade / ReturnFromCustomer, 3: Tedarikçiye İade / ReturnToSupplier, 4: Düzeltme / Adjustment, 5: Transfer / Transfer, 6: Açılış / Opening).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "MovedAt",
                schema: "inventory",
                table: "stock_documents",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Stok hareket tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "Lines",
                schema: "inventory",
                table: "stock_documents",
                type: "jsonb",
                nullable: false,
                comment: "İşlenen belge ürün satırları özeti (JSONB).",
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<Guid>(
                name: "DefaultWarehouseId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: true,
                comment: "Belge başlığından gelen varsayılan depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                comment: "Sayımın yapıldığı depo kimliği (inventory.warehouses.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_counts",
                type: "integer",
                nullable: false,
                comment: "Sayım durumu (0: Taslak / Draft, 1: Sayılıyor / Counting, 2: Onaylandı-İşlendi / Posted, 3: İptal Edildi / Cancelled).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "StartedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Sayım girişinin başladığı zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Sayımın onaylanıp farkların işlendiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_counts",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Sayım açıklaması/notları.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "CountNumber",
                schema: "inventory",
                table: "stock_counts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                comment: "Benzersiz sayım numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CountDate",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Sayım tarihi (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CancelledAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Sayımın iptal edildiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CancellationReason",
                schema: "inventory",
                table: "stock_counts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "İptal gerekçesi.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "AdjustmentVoucherId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: true,
                comment: "Sayım farkı varsa otomatik üretilen düzeltme fişi kimliği (inventory.stock_vouchers.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_count_lines",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                comment: "Sayım anındaki ortalama birim maliyet.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "SystemQuantity",
                schema: "inventory",
                table: "stock_count_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Sayım başlatıldığında sistemde görünen bakiye (snapshot).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<Guid>(
                name: "StockCountId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                comment: "Bağlı sayım kimliği (inventory.stock_counts.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                comment: "Ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_count_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Satır notu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "inventory",
                table: "stock_count_lines",
                type: "integer",
                nullable: false,
                comment: "Sayım içindeki sıra numarası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<decimal>(
                name: "CountedQuantity",
                schema: "inventory",
                table: "stock_count_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                comment: "Depoda fiilen sayılan miktar (fark = Counted - System).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true,
                comment: "Serinin şu an bulunduğu depo kimliği (inventory.warehouses.Id); satıldıysa NULL olabilir.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "serial_inventories",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın son güncellenme zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "serial_inventories",
                type: "integer",
                nullable: false,
                comment: "Seri durumu (0: Müsait / Available, 1: Rezerve-Yolda / Reserved, 2: Satıldı / Sold, 3: İade Edildi / Returned, 4: Hasarlı / Damaged).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumber",
                schema: "inventory",
                table: "serial_inventories",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Şirket içinde benzersiz tekil seri numarası.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                comment: "Ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "LotId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true,
                comment: "Varsa bağlı olduğu lot kimliği (inventory.stock_lots.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true,
                comment: "Bulunduğu lokasyon kimliği (inventory.warehouse_locations.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "WithholdingCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Varsayılan GİB tevkifat kodu (system.withholding_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "VatExemptionCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                comment: "Varsayılan GİB KDV istisna kodu (system.vat_exemption_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Ana ölçü birimi kodu (system.unit_codes.Code referansı; örn. C62, KGM).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<bool>(
                name: "TrackSerial",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                comment: "Ürünün tekil seri numarası takibine tabi olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<bool>(
                name: "TrackLot",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                comment: "Ürünün lot/parti ve son kullanma tarihi (SKT) takibine tabi olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "StockQuantity",
                schema: "inventory",
                table: "products",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                comment: "Tüm aktif depoların toplam fiili stok miktarı özeti (ana birim cinsinden).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<string>(
                name: "Sku",
                schema: "inventory",
                table: "products",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                comment: "Şirket içinde benzersiz stok/ürün kodu (SKU).",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<decimal>(
                name: "SalesVatRate",
                schema: "inventory",
                table: "products",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                comment: "Varsayılan satış KDV oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "SalesPrice",
                schema: "inventory",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "Varsayılan satış birim fiyatı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "PurchaseVatRate",
                schema: "inventory",
                table: "products",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                comment: "Varsayılan alış KDV oranı (%).",
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "PurchasePrice",
                schema: "inventory",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "Varsayılan alış birim fiyatı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<int>(
                name: "ProductType",
                schema: "inventory",
                table: "products",
                type: "integer",
                nullable: false,
                comment: "Kart türü (0: Mal/Ürün / Goods, 1: Hizmet / Service).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<bool>(
                name: "PriceIncludesVat",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                comment: "Tanımlı fiyatların KDV dahil olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "Name2",
                schema: "inventory",
                table: "products",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                comment: "İkinci ad (alternatif dil, kısa ad veya teknik tanım).",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "inventory",
                table: "products",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                comment: "Ürün veya hizmet adı.",
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                comment: "Ürünün aktif/işlem görebilir olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<string>(
                name: "Gtip",
                schema: "inventory",
                table: "products",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true,
                comment: "Gümrük Tarife İstatistik Pozisyonu (GTİP) kodu.",
                oldClrType: typeof(string),
                oldType: "character varying(12)",
                oldMaxLength: 12,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "inventory",
                table: "products",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                comment: "Ürün detaylı açıklaması.",
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "inventory",
                table: "products",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                comment: "Alış/satış fiyatı para birimi ISO 4217 kodu (örn. TRY, USD, EUR).",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: true,
                comment: "Ürün kategorisi kimliği (shared.categories.Id referansı; modüller arası gevşek bağlı).",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Brand",
                schema: "inventory",
                table: "products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "Ürün markası.",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "product_units",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                comment: "Alternatif birim kodu (system.unit_codes.Code).",
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "SalesPrice",
                schema: "inventory",
                table: "product_units",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "Bu birime özel satış fiyatı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "PurchasePrice",
                schema: "inventory",
                table: "product_units",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                comment: "Bu birime özel alış fiyatı.",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                comment: "Bağlı ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<decimal>(
                name: "Multiplier",
                schema: "inventory",
                table: "product_units",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                comment: "Ana birime dönüşüm çarpanı (örn. 1 Koli = 12 Adet için 12.000000).",
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "inventory",
                table: "product_images",
                type: "integer",
                nullable: false,
                comment: "Görsel galerisi sıralama numarası.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<long>(
                name: "SizeBytes",
                schema: "inventory",
                table: "product_images",
                type: "bigint",
                nullable: false,
                comment: "Dosya boyutu (bayt).",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                comment: "Bağlı ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "OriginalFileName",
                schema: "inventory",
                table: "product_images",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                comment: "Yüklenen dosyanın orijinal adı.",
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<string>(
                name: "ObjectKey",
                schema: "inventory",
                table: "product_images",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                comment: "Görselin nesne depolamadaki (MinIO/S3) anahtar yolu.",
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<bool>(
                name: "IsPrimary",
                schema: "inventory",
                table: "product_images",
                type: "boolean",
                nullable: false,
                comment: "Ürünün kapak/ana görseli olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "product_images",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Kaydın oluşturulma zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "ContentType",
                schema: "inventory",
                table: "product_images",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Görselin MIME tipi (örn. image/jpeg, image/png).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "Value",
                schema: "inventory",
                table: "product_barcodes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                comment: "Okutulabilir barkod metni/numarası (şirket içinde benzersiz).",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Symbology",
                schema: "inventory",
                table: "product_barcodes",
                type: "integer",
                nullable: false,
                comment: "Barkod semboloji tipi (0: Diğer / Other, 1: EAN-13, 2: EAN-8, 3: UPC-A, 4: Code128, 5: Code39, 6: ITF-14, 7: QR Code, 8: DataMatrix).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductUnitId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: true,
                comment: "Barkodun işaret ettiği ürün birimi (inventory.product_units.Id); NULL ise ana birimi temsil eder.",
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                comment: "Bağlı ürün kimliği (inventory.products.Id).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<bool>(
                name: "IsPrimary",
                schema: "inventory",
                table: "product_barcodes",
                type: "boolean",
                nullable: false,
                comment: "Ürün/birim için birincil (varsayılan) barkod olup olmadığı.",
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "RetryCount",
                schema: "inventory",
                table: "outbox_messages",
                type: "integer",
                nullable: false,
                comment: "Başarısız yayınlama deneme sayısı.",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi.",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                schema: "inventory",
                table: "outbox_messages",
                type: "jsonb",
                nullable: false,
                comment: "RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB).",
                oldClrType: typeof(string),
                oldType: "jsonb");

            migrationBuilder.AlterColumn<DateTime>(
                name: "OccurredOn",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockedUntil",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FailedOn",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "inventory",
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
                schema: "inventory",
                table: "outbox_messages",
                type: "text",
                nullable: true,
                comment: "Son başarısız denemenin hata mesajı veya istisna detayı.",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "outbox_messages",
                type: "uuid",
                nullable: false,
                comment: "Outbox mesajının benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "inventory",
                table: "inbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                comment: "Mesajın başarıyla işlendiği zaman (UTC).",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<string>(
                name: "Consumer",
                schema: "inventory",
                table: "inbox_messages",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                comment: "Mesajı işleyen RabbitMQ tüketici sınıfının tam adı.",
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<Guid>(
                name: "MessageId",
                schema: "inventory",
                table: "inbox_messages",
                type: "uuid",
                nullable: false,
                comment: "Tüketilen entegrasyon mesajının benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "barcode_sequences",
                type: "uuid",
                nullable: false,
                comment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Symbology",
                schema: "inventory",
                table: "barcode_sequences",
                type: "integer",
                nullable: false,
                comment: "Barkod semboloji tipi (0: Diğer / Other, 1: EAN-13, 2: EAN-8, 3: UPC-A, 4: Code128, 5: Code39, 6: ITF-14, 7: QR Code, 8: DataMatrix).",
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "inventory",
                table: "barcode_sequences",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                comment: "Barkod seri ön eki (örn. şirket EAN-13 öneki).",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<long>(
                name: "LastValue",
                schema: "inventory",
                table: "barcode_sequences",
                type: "bigint",
                nullable: false,
                comment: "En son üretilen ardışık numara.",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "barcode_sequences",
                type: "uuid",
                nullable: false,
                comment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.",
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "barcode_sequences",
                type: "uuid",
                nullable: false,
                comment: "Kaydın benzersiz kimliği (UUID).",
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("COMMENT ON SCHEMA inventory IS NULL;");
            migrationBuilder.AlterTable(
                name: "warehouses",
                schema: "inventory",
                oldComment: "Şirketin fiziksel veya sanal depo/mağaza tanımları.");

            migrationBuilder.AlterTable(
                name: "warehouse_stocks",
                schema: "inventory",
                oldComment: "Depo x ürün bazında anlık stok bakiyesi, rezervasyon, yoldaki transfer, kritik stok eşikleri ve hareketli ağırlıklı ortalama maliyet.");

            migrationBuilder.AlterTable(
                name: "warehouse_locations",
                schema: "inventory",
                oldComment: "Depo içi hiyerarşik raf, koridor, bölge ve göz (lokasyon) tanımları.");

            migrationBuilder.AlterTable(
                name: "stock_vouchers",
                schema: "inventory",
                oldComment: "Çok satırlı stok fişleri (giriş, çıkış, depolar arası 1/2 adımlı transfer, sayım/düzeltme ve açılış fişi).");

            migrationBuilder.AlterTable(
                name: "stock_voucher_sequences",
                schema: "inventory",
                oldComment: "Stok fiş türleri için yıl ve ön ek bazlı atomik sıra numarası sayaç tablosu.");

            migrationBuilder.AlterTable(
                name: "stock_voucher_lines",
                schema: "inventory",
                oldComment: "Stok fişi satırları; ürün, miktar, maliyet, lokasyon, lot/SKT ve seri numaralarını taşır.");

            migrationBuilder.AlterTable(
                name: "stock_reservations",
                schema: "inventory",
                oldComment: "Sipariş/teklif/iş emri için depo stoklarını geçici olarak ayıran rezervasyon kayıtları.");

            migrationBuilder.AlterTable(
                name: "stock_movements",
                schema: "inventory",
                oldComment: "Sadece ekleme (append-only) prensibiyle tutulan resmi stok hareket defteri; tüm giriş, çıkış, iade, transfer ve düzeltmelerin denetim izidir.");

            migrationBuilder.AlterTable(
                name: "stock_lots",
                schema: "inventory",
                oldComment: "Lot/parti bazlı stok bakiyeleri; üretim tarihi, son kullanma tarihi (SKT), karantina ve FEFO/FIFO tahsisi için kullanılır.");

            migrationBuilder.AlterTable(
                name: "stock_documents",
                schema: "inventory",
                oldComment: "Finance modülünden Outbox/Inbox üzerinden gelen fatura, irsaliye ve ticari fişlerin stok modülündeki idempotent işlenme kaydı.");

            migrationBuilder.AlterTable(
                name: "stock_counts",
                schema: "inventory",
                oldComment: "Depo fiili sayım oturumları; onaylandığında farklar için otomatik düzeltme fişi (SAYIM) oluşturulur.");

            migrationBuilder.AlterTable(
                name: "stock_count_lines",
                schema: "inventory",
                oldComment: "Stok sayım satırları; sistem bakiye snapshot'ı, sayılan miktar ve birim maliyeti tutar.");

            migrationBuilder.AlterTable(
                name: "serial_inventories",
                schema: "inventory",
                oldComment: "Seri numarası takipli ürünlerin tekil bazda depo, lokasyon, lot ve yaşam döngüsü durumu tablosu.");

            migrationBuilder.AlterTable(
                name: "products",
                schema: "inventory",
                oldComment: "Stok/ürün ve hizmet kartları ana tablosu; fiyat, KDV, birim, izlenebilirlik (lot/seri) ve tüm depoların toplam özet stok miktarını tutar.");

            migrationBuilder.AlterTable(
                name: "product_units",
                schema: "inventory",
                oldComment: "Ürünün alternatif ölçü birimleri ve ana birime göre çevrim katsayıları (örn. Koli = 12 Adet).");

            migrationBuilder.AlterTable(
                name: "product_images",
                schema: "inventory",
                oldComment: "Ürün görsellerinin üst verileri (gerçek dosya MinIO/S3 nesne depolamada saklanır).");

            migrationBuilder.AlterTable(
                name: "product_barcodes",
                schema: "inventory",
                oldComment: "Ürüne ve/veya alternatif birimine tanımlı barkodlar (EAN-13, Code128, QR vb.; şirket içinde benzersiz).");

            migrationBuilder.AlterTable(
                name: "outbox_messages",
                schema: "inventory",
                oldComment: "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar.");

            migrationBuilder.AlterTable(
                name: "inbox_messages",
                schema: "inventory",
                oldComment: "Idempotent Inbox tablosu; tüketilen RabbitMQ entegrasyon mesajlarının aynı tüketici tarafından tekrar işlenmesini engeller.");

            migrationBuilder.AlterTable(
                name: "barcode_sequences",
                schema: "inventory",
                oldComment: "Otomatik iç barkod üretimi için semboloji ve önek bazlı sıra numarası sayaç tablosu.");

            migrationBuilder.AlterColumn<bool>(
                name: "UseLocations",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Bu depoda raf/koridor/göz (lokasyon) takibinin aktif olup olmadığı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "warehouses",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                schema: "inventory",
                table: "warehouses",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Depo türü (0: Standart / Standard, 1: Mağaza / Store, 2: Transit / Transit, 3: Sanal / Virtual, 4: Konsinye / Consignment).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "PostalCode",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Depo posta kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "Phone",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Depo iletişim telefonu.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Depo veya mağaza adı.");

            migrationBuilder.AlterColumn<string>(
                name: "ManagerName",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "Depo sorumlusu adı soyadı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsDefault",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Belgede depo seçilmediğinde kullanılan varsayılan depo olup olmadığı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Deponun aktif/işleme açık olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "District",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Deponun bulunduğu ilçe adı.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Depo açıklaması.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "warehouses",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldComment: "Şirket içinde benzersiz depo kodu (örn. MERKEZ).");

            migrationBuilder.AlterColumn<string>(
                name: "City",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Deponun bulunduğu il adı.");

            migrationBuilder.AlterColumn<bool>(
                name: "AllowNegativeStock",
                schema: "inventory",
                table: "warehouses",
                type: "boolean",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true,
                oldComment: "Şirket negatif stok politikasını ezen depo bazlı izin (NULL ise şirket varsayılanı uygulanır).");

            migrationBuilder.AlterColumn<string>(
                name: "AddressLine",
                schema: "inventory",
                table: "warehouses",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Depo açık adresi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "warehouses",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReservedQuantity",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Aktif rezervasyonlarla ayrılmış stok miktarı (kullanılabilir = OnHand - Reserved).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "OnHandQuantity",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Depodaki fiili eldeki stok miktarı (ana birim).");

            migrationBuilder.AlterColumn<decimal>(
                name: "MinStockLevel",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true,
                oldComment: "Kritik/minimum stok uyarı eşiği.");

            migrationBuilder.AlterColumn<decimal>(
                name: "MaxStockLevel",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true,
                oldComment: "Maksimum stok seviyesi eşiği.");

            migrationBuilder.AlterColumn<decimal>(
                name: "InTransitInQuantity",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "2 adımlı transferlerle bu depoya doğru yolda olan (henüz teslim alınmamış) miktar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "AverageUnitCost",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldComment: "Hareketli ağırlıklı ortalama birim maliyet.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "warehouse_stocks",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "warehouse_locations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<int>(
                name: "Type",
                schema: "inventory",
                table: "warehouse_locations",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Lokasyon türü (0: Standart / Standard, 1: Mal Kabul / Receiving, 2: Sevkiyat / Shipping, 3: Karantina / Quarantine, 4: Hazırlık / Staging, 5: Hasarlı / Damaged).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ParentLocationId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Hiyerarşideki üst lokasyon kimliği (inventory.warehouse_locations.Id); NULL ise kök.");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "inventory",
                table: "warehouse_locations",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Lokasyon adı/açıklaması.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsPickable",
                schema: "inventory",
                table: "warehouse_locations",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Sipariş/sevkiyat toplamasında bu lokasyondan ürün çekilip çekilemeyeceği.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "inventory",
                table: "warehouse_locations",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Lokasyonun aktif olup olmadığı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "warehouse_locations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "inventory",
                table: "warehouse_locations",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Depo içinde benzersiz lokasyon kodu (örn. A-01-R2).");

            migrationBuilder.AlterColumn<string>(
                name: "Barcode",
                schema: "inventory",
                table: "warehouse_locations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true,
                oldComment: "El terminali taraması için opsiyonel lokasyon barkodu.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "warehouse_locations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ana/kaynak depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<int>(
                name: "VoucherType",
                schema: "inventory",
                table: "stock_vouchers",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fiş türü (0: Giriş / Receipt, 1: Çıkış / Issue, 2: Transfer / Transfer, 3: Düzeltme / Adjustment, 4: Açılış / Opening).");

            migrationBuilder.AlterColumn<string>(
                name: "VoucherNumber",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Otomatik numaralı fiş kodu (örn. GMY-2026-000001, TRF-2026-000001).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "VoucherDate",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Fiş belge tarihi (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TargetWarehouseId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Transfer fişlerinde hedef depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_vouchers",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fiş durumu (0: Taslak / Draft, 1: Yolda / InTransit, 2: İşlendi / Posted, 3: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceDocument",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Harici veya ilişkili belge numarası referansı.");

            migrationBuilder.AlterColumn<string>(
                name: "ReasonCode",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Düzeltme/hareket neden kodu (örn. SAYIM, FIRE, HASAR).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Fişin stok defterine kesin işlendiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Fiş açıklaması/notları.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DispatchedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "2 adımlı transferde kaynak depodan sevk zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CancelledAt",
                schema: "inventory",
                table: "stock_vouchers",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Fişin iptal edildiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "CancellationReason",
                schema: "inventory",
                table: "stock_vouchers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "İptal gerekçesi.");

            migrationBuilder.AlterColumn<bool>(
                name: "AutoReceive",
                schema: "inventory",
                table: "stock_vouchers",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Transferin tek adımda otomatik teslim alınıp alınmayacağı (false ise 2 adımlı InTransit akışı).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_vouchers",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "Year",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Sayacın ait olduğu takvim yılı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Fiş numara ön eki (örn. GMY, CMY, TRF, DUZ, ACL).");

            migrationBuilder.AlterColumn<long>(
                name: "LastValue",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "En son üretilen sıra numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_voucher_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true,
                oldComment: "Satır birim maliyeti.");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Hareket birimi kodu (system.unit_codes.Code).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TargetLocationId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Transferde hedef lokasyon kimliği (inventory.warehouse_locations.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "StockVoucherId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı stok fişi kimliği (inventory.stock_vouchers.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumbers",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldComment: "Seri takipli ürünlerde işlenen seri numaraları listesi (JSONB dizi).");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReceivedQuantity",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true,
                oldComment: "2 adımlı transferde hedef depoda teslim alınan miktar.");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Fiş satır miktarı (belirtilen birim cinsinden).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Satır notu.");

            migrationBuilder.AlterColumn<string>(
                name: "LotNumber",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60,
                oldNullable: true,
                oldComment: "Lot takipli ürünlerde parti/lot numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kaynak/işlem lokasyon kimliği (inventory.warehouse_locations.Id).");

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Fiş içindeki sıra numarası.");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpiryDate",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true,
                oldComment: "Lot takipli ürünlerde son kullanma tarihi (SKT).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_voucher_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Rezerve edilen depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_reservations",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Rezervasyon durumu (0: Aktif / Active, 1: Tüketildi / Consumed, 2: Serbest Bırakıldı / Released, 3: Süresi Doldu / Expired).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ResolvedAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Tüketilme, serbest bırakılma veya süre dolum zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceType",
                schema: "inventory",
                table: "stock_reservations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldNullable: true,
                oldComment: "Kaynak belge tipi (örn. Order, Quotation).");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceNumber",
                schema: "inventory",
                table: "stock_reservations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Kaynak belgenin okunabilir numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ReferenceId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kaynak belgenin kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "inventory",
                table: "stock_reservations",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Rezerve edilen miktar (ana birim).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Rezerve edilen ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_reservations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Rezervasyon notu.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpiresAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Rezervasyonun otomatik düşeceği son geçerlilik zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_reservations",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_reservations",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Hareketin gerçekleştiği depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "VoucherId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Stok fişinden kaynaklandıysa fiş kimliği (inventory.stock_vouchers.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitQuantity",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true,
                oldComment: "Belge satırındaki orijinal birim miktarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldNullable: true,
                oldComment: "Hareket birim maliyeti.");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Belge satırında kullanılan birim kodu.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<string>(
                name: "SourceType",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true,
                oldComment: "Kaynağın türü (örn. Invoice, Despatch, CommercialReceipt, Voucher).");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Kaynak belgenin benzersiz kimliği (çift stok kaydını önlemek için tekillik anahtarında kullanılır).");

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumber",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Seri takipli üründe ilgili seri numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceDocument",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Fatura, irsaliye veya fiş belge numarası.");

            migrationBuilder.AlterColumn<string>(
                name: "ReasonCode",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "Varsa neden kodu (örn. SAYIM, FIRE).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Ana birim cinsinden işaretli miktar (+ giriş, - çıkış).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_movements",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Hareket açıklaması.");

            migrationBuilder.AlterColumn<int>(
                name: "MovementType",
                schema: "inventory",
                table: "stock_movements",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Hareket türü (0: Alış / Purchase, 1: Satış / Sale, 2: Müşteriden İade / ReturnFromCustomer, 3: Tedarikçiye İade / ReturnToSupplier, 4: Düzeltme / Adjustment, 5: Transfer / Transfer, 6: Açılış / Opening).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "MovedAt",
                schema: "inventory",
                table: "stock_movements",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Hareketin geçerli olduğu tarih/saat (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "LotId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Lot takipli ürünlerde parti kimliği (inventory.stock_lots.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Lokasyon takipli depolarda raf/göz kimliği (inventory.warehouse_locations.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CounterWarehouseId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Transfer hareketlerinde karşı depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "BalanceAfter",
                schema: "inventory",
                table: "stock_movements",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true,
                oldComment: "Bu hareket sonrası ilgili depodaki ürün bakiyesi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_movements",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Lotun bulunduğu depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_lots",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_lots",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldComment: "Lotun birim giriş maliyeti.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "ReservedQuantity",
                schema: "inventory",
                table: "stock_lots",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Lottan rezerve edilmiş miktar.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "OnHandQuantity",
                schema: "inventory",
                table: "stock_lots",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Lottaki fiili stok miktarı.");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_lots",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Lot ile ilgili ek notlar.");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ManufactureDate",
                schema: "inventory",
                table: "stock_lots",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true,
                oldComment: "Üretim tarihi.");

            migrationBuilder.AlterColumn<string>(
                name: "LotNumber",
                schema: "inventory",
                table: "stock_lots",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60,
                oldComment: "Depo ve ürün bazında benzersiz lot/parti numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Lotun bulunduğu lokasyon kimliği (inventory.warehouse_locations.Id).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsQuarantined",
                schema: "inventory",
                table: "stock_lots",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Lotun karantinada (çıkışa kapalı) olup olmadığı.");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "ExpiryDate",
                schema: "inventory",
                table: "stock_lots",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true,
                oldComment: "Son kullanma tarihi (SKT); FEFO önceliklendirmesinde kullanılır.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_lots",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_lots",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Warnings",
                schema: "inventory",
                table: "stock_documents",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldComment: "İşleme sırasında oluşan uyarılar (örn. negatif stok uyarısı; JSONB).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_documents",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Stok işleme durumu (0: İşlendi / Posted, 1: Mahsup Ediliyor / SettingOff, 2: İptal Edildi / Cancelled, 3: İrsaliyelerle Karşılandı / CoveredByDespatches).");

            migrationBuilder.AlterColumn<string>(
                name: "SourceType",
                schema: "inventory",
                table: "stock_documents",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Kaynak belge tipi (örn. Invoice, Despatch, CommercialReceipt).");

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Finance modülündeki kaynak belgenin kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Reference",
                schema: "inventory",
                table: "stock_documents",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Kaynak belgenin numarası.");

            migrationBuilder.AlterColumn<int>(
                name: "MovementType",
                schema: "inventory",
                table: "stock_documents",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Uygulanan stok hareket türü (0: Alış / Purchase, 1: Satış / Sale, 2: Müşteriden İade / ReturnFromCustomer, 3: Tedarikçiye İade / ReturnToSupplier, 4: Düzeltme / Adjustment, 5: Transfer / Transfer, 6: Açılış / Opening).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "MovedAt",
                schema: "inventory",
                table: "stock_documents",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Stok hareket tarihi (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "Lines",
                schema: "inventory",
                table: "stock_documents",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldComment: "İşlenen belge ürün satırları özeti (JSONB).");

            migrationBuilder.AlterColumn<Guid>(
                name: "DefaultWarehouseId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Belge başlığından gelen varsayılan depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_documents",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Sayımın yapıldığı depo kimliği (inventory.warehouses.Id).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "stock_counts",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Sayım durumu (0: Taslak / Draft, 1: Sayılıyor / Counting, 2: Onaylandı-İşlendi / Posted, 3: İptal Edildi / Cancelled).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "StartedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Sayım girişinin başladığı zaman (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Sayımın onaylanıp farkların işlendiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_counts",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Sayım açıklaması/notları.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "CountNumber",
                schema: "inventory",
                table: "stock_counts",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldComment: "Benzersiz sayım numarası.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CountDate",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Sayım tarihi (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CancelledAt",
                schema: "inventory",
                table: "stock_counts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Sayımın iptal edildiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "CancellationReason",
                schema: "inventory",
                table: "stock_counts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "İptal gerekçesi.");

            migrationBuilder.AlterColumn<Guid>(
                name: "AdjustmentVoucherId",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Sayım farkı varsa otomatik üretilen düzeltme fişi kimliği (inventory.stock_vouchers.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_counts",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitCost",
                schema: "inventory",
                table: "stock_count_lines",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldComment: "Sayım anındaki ortalama birim maliyet.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "SystemQuantity",
                schema: "inventory",
                table: "stock_count_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Sayım başlatıldığında sistemde görünen bakiye (snapshot).");

            migrationBuilder.AlterColumn<Guid>(
                name: "StockCountId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı sayım kimliği (inventory.stock_counts.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "inventory",
                table: "stock_count_lines",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldNullable: true,
                oldComment: "Satır notu.");

            migrationBuilder.AlterColumn<int>(
                name: "LineNumber",
                schema: "inventory",
                table: "stock_count_lines",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Sayım içindeki sıra numarası.");

            migrationBuilder.AlterColumn<decimal>(
                name: "CountedQuantity",
                schema: "inventory",
                table: "stock_count_lines",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true,
                oldComment: "Depoda fiilen sayılan miktar (fark = Counted - System).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "stock_count_lines",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "WarehouseId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Serinin şu an bulunduğu depo kimliği (inventory.warehouses.Id); satıldıysa NULL olabilir.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                schema: "inventory",
                table: "serial_inventories",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın son güncellenme zamanı (UTC).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "inventory",
                table: "serial_inventories",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Seri durumu (0: Müsait / Available, 1: Rezerve-Yolda / Reserved, 2: Satıldı / Sold, 3: İade Edildi / Returned, 4: Hasarlı / Damaged).");

            migrationBuilder.AlterColumn<string>(
                name: "SerialNumber",
                schema: "inventory",
                table: "serial_inventories",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Şirket içinde benzersiz tekil seri numarası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "LotId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Varsa bağlı olduğu lot kimliği (inventory.stock_lots.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "LocationId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Bulunduğu lokasyon kimliği (inventory.warehouse_locations.Id).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "serial_inventories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "WithholdingCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Varsayılan GİB tevkifat kodu (system.withholding_codes.Code).");

            migrationBuilder.AlterColumn<string>(
                name: "VatExemptionCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true,
                oldComment: "Varsayılan GİB KDV istisna kodu (system.vat_exemption_codes.Code).");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "products",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Ana ölçü birimi kodu (system.unit_codes.Code referansı; örn. C62, KGM).");

            migrationBuilder.AlterColumn<bool>(
                name: "TrackSerial",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Ürünün tekil seri numarası takibine tabi olup olmadığı.");

            migrationBuilder.AlterColumn<bool>(
                name: "TrackLot",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Ürünün lot/parti ve son kullanma tarihi (SKT) takibine tabi olup olmadığı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "StockQuantity",
                schema: "inventory",
                table: "products",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldComment: "Tüm aktif depoların toplam fiili stok miktarı özeti (ana birim cinsinden).");

            migrationBuilder.AlterColumn<string>(
                name: "Sku",
                schema: "inventory",
                table: "products",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "Şirket içinde benzersiz stok/ürün kodu (SKU).");

            migrationBuilder.AlterColumn<decimal>(
                name: "SalesVatRate",
                schema: "inventory",
                table: "products",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldComment: "Varsayılan satış KDV oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "SalesPrice",
                schema: "inventory",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "Varsayılan satış birim fiyatı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "PurchaseVatRate",
                schema: "inventory",
                table: "products",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldComment: "Varsayılan alış KDV oranı (%).");

            migrationBuilder.AlterColumn<decimal>(
                name: "PurchasePrice",
                schema: "inventory",
                table: "products",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "Varsayılan alış birim fiyatı.");

            migrationBuilder.AlterColumn<int>(
                name: "ProductType",
                schema: "inventory",
                table: "products",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Kart türü (0: Mal/Ürün / Goods, 1: Hizmet / Service).");

            migrationBuilder.AlterColumn<bool>(
                name: "PriceIncludesVat",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Tanımlı fiyatların KDV dahil olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "Name2",
                schema: "inventory",
                table: "products",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldNullable: true,
                oldComment: "İkinci ad (alternatif dil, kısa ad veya teknik tanım).");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "inventory",
                table: "products",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150,
                oldComment: "Ürün veya hizmet adı.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                schema: "inventory",
                table: "products",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Ürünün aktif/işlem görebilir olup olmadığı.");

            migrationBuilder.AlterColumn<string>(
                name: "Gtip",
                schema: "inventory",
                table: "products",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(12)",
                oldMaxLength: 12,
                oldNullable: true,
                oldComment: "Gümrük Tarife İstatistik Pozisyonu (GTİP) kodu.");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "inventory",
                table: "products",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000,
                oldNullable: true,
                oldComment: "Ürün detaylı açıklaması.");

            migrationBuilder.AlterColumn<string>(
                name: "Currency",
                schema: "inventory",
                table: "products",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldComment: "Alış/satış fiyatı para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Ürün kategorisi kimliği (shared.categories.Id referansı; modüller arası gevşek bağlı).");

            migrationBuilder.AlterColumn<string>(
                name: "Brand",
                schema: "inventory",
                table: "products",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "Ürün markası.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "products",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "UnitCode",
                schema: "inventory",
                table: "product_units",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldComment: "Alternatif birim kodu (system.unit_codes.Code).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "SalesPrice",
                schema: "inventory",
                table: "product_units",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "Bu birime özel satış fiyatı.");

            migrationBuilder.AlterColumn<decimal>(
                name: "PurchasePrice",
                schema: "inventory",
                table: "product_units",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldComment: "Bu birime özel alış fiyatı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<decimal>(
                name: "Multiplier",
                schema: "inventory",
                table: "product_units",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,6)",
                oldPrecision: 18,
                oldScale: 6,
                oldComment: "Ana birime dönüşüm çarpanı (örn. 1 Koli = 12 Adet için 12.000000).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "product_units",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "SortOrder",
                schema: "inventory",
                table: "product_images",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Görsel galerisi sıralama numarası.");

            migrationBuilder.AlterColumn<long>(
                name: "SizeBytes",
                schema: "inventory",
                table: "product_images",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "Dosya boyutu (bayt).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<string>(
                name: "OriginalFileName",
                schema: "inventory",
                table: "product_images",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255,
                oldComment: "Yüklenen dosyanın orijinal adı.");

            migrationBuilder.AlterColumn<string>(
                name: "ObjectKey",
                schema: "inventory",
                table: "product_images",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500,
                oldComment: "Görselin nesne depolamadaki (MinIO/S3) anahtar yolu.");

            migrationBuilder.AlterColumn<bool>(
                name: "IsPrimary",
                schema: "inventory",
                table: "product_images",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Ürünün kapak/ana görseli olup olmadığı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                schema: "inventory",
                table: "product_images",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Kaydın oluşturulma zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "ContentType",
                schema: "inventory",
                table: "product_images",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Görselin MIME tipi (örn. image/jpeg, image/png).");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "product_images",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<string>(
                name: "Value",
                schema: "inventory",
                table: "product_barcodes",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldComment: "Okutulabilir barkod metni/numarası (şirket içinde benzersiz).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Symbology",
                schema: "inventory",
                table: "product_barcodes",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Barkod semboloji tipi (0: Diğer / Other, 1: EAN-13, 2: EAN-8, 3: UPC-A, 4: Code128, 5: Code39, 6: ITF-14, 7: QR Code, 8: DataMatrix).");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductUnitId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true,
                oldComment: "Barkodun işaret ettiği ürün birimi (inventory.product_units.Id); NULL ise ana birimi temsil eder.");

            migrationBuilder.AlterColumn<Guid>(
                name: "ProductId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Bağlı ürün kimliği (inventory.products.Id).");

            migrationBuilder.AlterColumn<bool>(
                name: "IsPrimary",
                schema: "inventory",
                table: "product_barcodes",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldComment: "Ürün/birim için birincil (varsayılan) barkod olup olmadığı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "product_barcodes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<int>(
                name: "RetryCount",
                schema: "inventory",
                table: "outbox_messages",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Başarısız yayınlama deneme sayısı.");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi.");

            migrationBuilder.AlterColumn<string>(
                name: "Payload",
                schema: "inventory",
                table: "outbox_messages",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldComment: "RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "OccurredOn",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "LockedUntil",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FailedOn",
                schema: "inventory",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldComment: "Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "EventType",
                schema: "inventory",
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
                schema: "inventory",
                table: "outbox_messages",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComment: "Son başarısız denemenin hata mesajı veya istisna detayı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "outbox_messages",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Outbox mesajının benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ProcessedOn",
                schema: "inventory",
                table: "inbox_messages",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldComment: "Mesajın başarıyla işlendiği zaman (UTC).");

            migrationBuilder.AlterColumn<string>(
                name: "Consumer",
                schema: "inventory",
                table: "inbox_messages",
                type: "character varying(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(250)",
                oldMaxLength: 250,
                oldComment: "Mesajı işleyen RabbitMQ tüketici sınıfının tam adı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "MessageId",
                schema: "inventory",
                table: "inbox_messages",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Tüketilen entegrasyon mesajının benzersiz kimliği (UUID).");

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                schema: "inventory",
                table: "barcode_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kiracı (abone organizasyon) kimliği — PostgreSQL RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<int>(
                name: "Symbology",
                schema: "inventory",
                table: "barcode_sequences",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldComment: "Barkod semboloji tipi (0: Diğer / Other, 1: EAN-13, 2: EAN-8, 3: UPC-A, 4: Code128, 5: Code39, 6: ITF-14, 7: QR Code, 8: DataMatrix).");

            migrationBuilder.AlterColumn<string>(
                name: "Prefix",
                schema: "inventory",
                table: "barcode_sequences",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldComment: "Barkod seri ön eki (örn. şirket EAN-13 öneki).");

            migrationBuilder.AlterColumn<long>(
                name: "LastValue",
                schema: "inventory",
                table: "barcode_sequences",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldComment: "En son üretilen ardışık numara.");

            migrationBuilder.AlterColumn<Guid>(
                name: "CompanyId",
                schema: "inventory",
                table: "barcode_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Şirket kimliği — çoklu şirket RLS izolasyon anahtarı.");

            migrationBuilder.AlterColumn<Guid>(
                name: "Id",
                schema: "inventory",
                table: "barcode_sequences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldComment: "Kaydın benzersiz kimliği (UUID).");
        }
    }
}
