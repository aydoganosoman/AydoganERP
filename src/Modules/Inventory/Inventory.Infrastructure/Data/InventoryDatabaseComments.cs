using BuildingBlocks.Infrastructure.Data;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Data;

internal static class InventoryDatabaseComments
{
    public static void ApplyInventoryDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<Product>(
            "Stok/ürün ve hizmet kartları ana tablosu; fiyat, KDV, birim, izlenebilirlik (lot/seri) ve tüm depoların toplam özet stok miktarını tutar."
        );
        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Ürün veya hizmet adı.");
            entity.Property(e => e.Name2).HasComment("İkinci ad (alternatif dil, kısa ad veya teknik tanım).");
            entity.Property(e => e.Sku).HasComment("Şirket içinde benzersiz stok/ürün kodu (SKU).");
            entity.Property(e => e.Description).HasComment("Ürün detaylı açıklaması.");
            entity.Property(e => e.ProductType).HasComment("Kart türü (0: Mal/Ürün / Goods, 1: Hizmet / Service).");
            entity.Property(e => e.UnitCode).HasComment("Ana ölçü birimi kodu (system.unit_codes.Code referansı; örn. C62, KGM).");
            entity.Property(e => e.BrandId).HasComment("Bağlı merkezi marka kataloğu kimliği (inventory.brands.Id referansı).");
            entity.Property(e => e.Brand).HasComment("Ürün markası.");
            entity.Property(e => e.Gtip).HasComment("Gümrük Tarife İstatistik Pozisyonu (GTİP) kodu.");
            entity.Property(e => e.OriginCountryCode).HasComment("Ürünün menşei ülke ISO 3166-1 alpha-2 kodu (system.countries.Code referansı; hizmetlerde NULL).");
            entity.Property(e => e.OriginCountryName).HasComment("Ürünün menşei ülke Türkçe adı anlık kopyası (hizmetlerde NULL).");
            entity.Property(e => e.CategoryId).HasComment("Ürün kategorisi kimliği (shared.categories.Id referansı; modüller arası gevşek bağlı).");
            entity.Property(e => e.Currency).HasComment("Alış/satış fiyatı para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.PurchasePrice).HasComment("Varsayılan alış birim fiyatı.");
            entity.Property(e => e.SalesPrice).HasComment("Varsayılan satış birim fiyatı.");
            entity.Property(e => e.PriceIncludesVat).HasComment("Tanımlı fiyatların KDV dahil olup olmadığı.");
            entity.Property(e => e.PurchaseVatRate).HasComment("Varsayılan alış KDV oranı (%).");
            entity.Property(e => e.SalesVatRate).HasComment("Varsayılan satış KDV oranı (%).");
            entity.Property(e => e.VatExemptionCode).HasComment("Varsayılan GİB KDV istisna kodu (system.vat_exemption_codes.Code).");
            entity.Property(e => e.WithholdingCode).HasComment("Varsayılan GİB tevkifat kodu (system.withholding_codes.Code).");
            entity.Property(e => e.StockQuantity).HasComment("Tüm aktif depoların toplam fiili stok miktarı özeti (ana birim cinsinden).");
            entity.Property(e => e.TrackLot).HasComment("Ürünün lot/parti ve son kullanma tarihi (SKT) takibine tabi olup olmadığı.");
            entity.Property(e => e.TrackSerial).HasComment("Ürünün tekil seri numarası takibine tabi olup olmadığı.");
            entity.Property(e => e.IsActive).HasComment("Ürünün aktif/işlem görebilir olup olmadığı.");
        });

        modelBuilder.CommentTable<Brand>(
            "Şirket bazlı merkezi ürün markaları kataloğu; tüm kullanıcılar arasında ortak kullanılır ve ürün kartlarından referans verilir."
        );
        modelBuilder.Entity<Brand>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Marka adı (şirket içinde benzersiz).");
            entity.Property(e => e.Code).HasComment("Opsiyonel marka kodu (şirket içinde benzersiz).");
            entity.Property(e => e.IsActive).HasComment("Markanın aktif/seçilebilir olup olmadığı.");
            entity.Property(e => e.CreatedAtUtc).HasComment("Kaydın oluşturulma zamanı (UTC).");
            entity.Property(e => e.UpdatedAtUtc).HasComment("Kaydın son güncellenme zamanı (UTC).");
        });

        modelBuilder.CommentTable<PriceList>(
            "Şirket bazlı adlandırılmış fiyat listesi tanımları (örn. Perakende, Toptan, Bayi)."
        );
        modelBuilder.Entity<PriceList>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Fiyat listesi kodu (şirket içinde benzersiz).");
            entity.Property(e => e.Name).HasComment("Fiyat listesi adı.");
            entity.Property(e => e.Direction).HasComment("Fiyat yönü (0: Satış / Sales, 1: Alış / Purchase).");
            entity.Property(e => e.Currency).HasComment("Varsayılan para birimi ISO 4217 kodu.");
            entity.Property(e => e.PriceIncludesVat).HasComment("Fiyatlara KDV dahil olup olmadığı.");
            entity.Property(e => e.IsDefault).HasComment("Kendi yön ve para biriminde varsayılan fiyat listesi olup olmadığı.");
            entity.Property(e => e.IsActive).HasComment("Fiyat listesinin aktif olup olmadığı.");
            entity.Property(e => e.SortOrder).HasComment("Listeleme sıralama numarası.");
            entity.Property(e => e.CreatedAtUtc).HasComment("Kaydın oluşturulma zamanı (UTC).");
            entity.Property(e => e.UpdatedAtUtc).HasComment("Kaydın son güncellenme zamanı (UTC).");
        });

        modelBuilder.CommentTable<ProductPrice>(
            "Ürün ve ölçü birimi bazında birden fazla adlandırılmış satış/alış fiyatı satırı."
        );
        modelBuilder.Entity<ProductPrice>(entity =>
        {
            entity.Property(e => e.ProductId).HasComment("Bağlı ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.ProductUnitId).HasComment("Bağlı ürün birimi kimliği (inventory.product_units.Id); NULL ise ana birimi temsil eder.");
            entity.Property(e => e.UnitCode).HasComment("Fiyatın geçerli olduğu ölçü birimi kodu.");
            entity.Property(e => e.PriceListId).HasComment("Bağlı fiyat listesi tanımı (inventory.price_lists.Id); liste silinirse NULL olur.");
            entity.Property(e => e.PriceName).HasComment("Fiyat adı (örn. Perakende, Toptan, Bayi).");
            entity.Property(e => e.Direction).HasComment("Fiyat yönü (0: Satış / Sales, 1: Alış / Purchase).");
            entity.Property(e => e.Amount).HasComment("Birim fiyat tutarı (4 ondalık hassasiyet).");
            entity.Property(e => e.Currency).HasComment("Fiyat para birimi ISO 4217 kodu.");
            entity.Property(e => e.PriceIncludesVat).HasComment("Fiyat tutarının KDV dahil olup olmadığı.");
            entity.Property(e => e.IsDefault).HasComment("Aynı birim, yön ve para biriminde varsayılan fiyat olup olmadığı.");
            entity.Property(e => e.MinQuantity).HasComment("Bu fiyatın geçerli olması için opsiyonel minimum miktar.");
            entity.Property(e => e.ValidFrom).HasComment("Opsiyonel geçerlilik başlangıç tarihi.");
            entity.Property(e => e.ValidTo).HasComment("Opsiyonel geçerlilik bitiş tarihi.");
        });

        modelBuilder.CommentTable<ProductUnit>(
            "Ürünün alternatif ölçü birimleri ve ana birime göre çevrim katsayıları (örn. Koli = 12 Adet)."
        );
        modelBuilder.Entity<ProductUnit>(entity =>
        {
            entity.Property(e => e.ProductId).HasComment("Bağlı ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.UnitCode).HasComment("Alternatif birim kodu (system.unit_codes.Code).");
            entity.Property(e => e.Multiplier).HasComment("Ana birime dönüşüm çarpanı (örn. 1 Koli = 12 Adet için 12.000000).");
            entity.Property(e => e.PurchasePrice).HasComment("Bu birime özel alış fiyatı.");
            entity.Property(e => e.SalesPrice).HasComment("Bu birime özel satış fiyatı.");
        });

        modelBuilder.CommentTable<ProductBarcode>(
            "Ürüne ve/veya alternatif birimine tanımlı barkodlar (EAN-13, Code128, QR vb.; şirket içinde benzersiz)."
        );
        modelBuilder.Entity<ProductBarcode>(entity =>
        {
            entity.Property(e => e.ProductId).HasComment("Bağlı ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.ProductUnitId).HasComment("Barkodun işaret ettiği ürün birimi (inventory.product_units.Id); NULL ise ana birimi temsil eder.");
            entity.Property(e => e.Value).HasComment("Okutulabilir barkod metni/numarası (şirket içinde benzersiz).");
            entity.Property(e => e.Symbology).HasComment("Barkod semboloji tipi (0: Diğer / Other, 1: EAN-13, 2: EAN-8, 3: UPC-A, 4: Code128, 5: Code39, 6: ITF-14, 7: QR Code, 8: DataMatrix).");
            entity.Property(e => e.IsPrimary).HasComment("Ürün/birim için birincil (varsayılan) barkod olup olmadığı.");
        });

        modelBuilder.CommentTable<ProductImage>(
            "Ürün görsellerinin üst verileri (gerçek dosya MinIO/S3 nesne depolamada saklanır)."
        );
        modelBuilder.Entity<ProductImage>(entity =>
        {
            entity.Property(e => e.ProductId).HasComment("Bağlı ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.ObjectKey).HasComment("Görselin nesne depolamadaki (MinIO/S3) anahtar yolu.");
            entity.Property(e => e.OriginalFileName).HasComment("Yüklenen dosyanın orijinal adı.");
            entity.Property(e => e.ContentType).HasComment("Görselin MIME tipi (örn. image/jpeg, image/png).");
            entity.Property(e => e.SizeBytes).HasComment("Dosya boyutu (bayt).");
            entity.Property(e => e.IsPrimary).HasComment("Ürünün kapak/ana görseli olup olmadığı.");
            entity.Property(e => e.SortOrder).HasComment("Görsel galerisi sıralama numarası.");
        });

        modelBuilder.CommentTable<Warehouse>(
            "Şirketin fiziksel veya sanal depo/mağaza tanımları."
        );
        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Şirket içinde benzersiz depo kodu (örn. MERKEZ).");
            entity.Property(e => e.Name).HasComment("Depo veya mağaza adı.");
            entity.Property(e => e.Type).HasComment("Depo türü (0: Standart / Standard, 1: Mağaza / Store, 2: Transit / Transit, 3: Sanal / Virtual, 4: Konsinye / Consignment).");
            entity.Property(e => e.Description).HasComment("Depo açıklaması.");
            entity.Property(e => e.City).HasComment("Deponun bulunduğu il adı.");
            entity.Property(e => e.District).HasComment("Deponun bulunduğu ilçe adı.");
            entity.Property(e => e.CityId).HasComment("Deponun bulunduğu il referans kimliği (system.cities.Id).");
            entity.Property(e => e.DistrictId).HasComment("Deponun bulunduğu ilçe referans kimliği (system.districts.Id).");
            entity.Property(e => e.Latitude).HasComment("Depo coğrafi enlem koordinatı (WGS84, -90..90).");
            entity.Property(e => e.Longitude).HasComment("Depo coğrafi boylam koordinatı (WGS84, -180..180).");
            entity.Property(e => e.AddressLine).HasComment("Depo açık adresi.");
            entity.Property(e => e.PostalCode).HasComment("Depo posta kodu.");
            entity.Property(e => e.ManagerName).HasComment("Depo sorumlusu adı soyadı.");
            entity.Property(e => e.Phone).HasComment("Depo iletişim telefonu.");
            entity.Property(e => e.IsDefault).HasComment("Belgede depo seçilmediğinde kullanılan varsayılan depo olup olmadığı.");
            entity.Property(e => e.UseLocations).HasComment("Bu depoda raf/koridor/göz (lokasyon) takibinin aktif olup olmadığı.");
            entity.Property(e => e.AllowNegativeStock).HasComment("Şirket negatif stok politikasını ezen depo bazlı izin (NULL ise şirket varsayılanı uygulanır).");
            entity.Property(e => e.IsActive).HasComment("Deponun aktif/işleme açık olup olmadığı.");
        });

        modelBuilder.CommentTable<WarehouseLocation>(
            "Depo içi hiyerarşik raf, koridor, bölge ve göz (lokasyon) tanımları."
        );
        modelBuilder.Entity<WarehouseLocation>(entity =>
        {
            entity.Property(e => e.WarehouseId).HasComment("Bağlı depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.ParentLocationId).HasComment("Hiyerarşideki üst lokasyon kimliği (inventory.warehouse_locations.Id); NULL ise kök.");
            entity.Property(e => e.Code).HasComment("Depo içinde benzersiz lokasyon kodu (örn. A-01-R2).");
            entity.Property(e => e.Name).HasComment("Lokasyon adı/açıklaması.");
            entity.Property(e => e.Type).HasComment("Lokasyon türü (0: Standart / Standard, 1: Mal Kabul / Receiving, 2: Sevkiyat / Shipping, 3: Karantina / Quarantine, 4: Hazırlık / Staging, 5: Hasarlı / Damaged).");
            entity.Property(e => e.Barcode).HasComment("El terminali taraması için opsiyonel lokasyon barkodu.");
            entity.Property(e => e.IsPickable).HasComment("Sipariş/sevkiyat toplamasında bu lokasyondan ürün çekilip çekilemeyeceği.");
            entity.Property(e => e.IsActive).HasComment("Lokasyonun aktif olup olmadığı.");
            entity.Property(e => e.Latitude).HasComment("Lokasyon coğrafi enlem koordinatı (WGS84, -90..90).");
            entity.Property(e => e.Longitude).HasComment("Lokasyon coğrafi boylam koordinatı (WGS84, -180..180).");
        });

        modelBuilder.CommentTable<StockLot>(
            "Lot/parti bazlı stok bakiyeleri; üretim tarihi, son kullanma tarihi (SKT), karantina ve FEFO/FIFO tahsisi için kullanılır."
        );
        modelBuilder.Entity<StockLot>(entity =>
        {
            entity.Property(e => e.ProductId).HasComment("Ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.WarehouseId).HasComment("Lotun bulunduğu depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.LocationId).HasComment("Lotun bulunduğu lokasyon kimliği (inventory.warehouse_locations.Id).");
            entity.Property(e => e.LotNumber).HasComment("Depo ve ürün bazında benzersiz lot/parti numarası.");
            entity.Property(e => e.ManufactureDate).HasComment("Üretim tarihi.");
            entity.Property(e => e.ExpiryDate).HasComment("Son kullanma tarihi (SKT); FEFO önceliklendirmesinde kullanılır.");
            entity.Property(e => e.OnHandQuantity).HasComment("Lottaki fiili stok miktarı.");
            entity.Property(e => e.ReservedQuantity).HasComment("Lottan rezerve edilmiş miktar.");
            entity.Property(e => e.UnitCost).HasComment("Lotun birim giriş maliyeti.");
            entity.Property(e => e.IsQuarantined).HasComment("Lotun karantinada (çıkışa kapalı) olup olmadığı.");
            entity.Property(e => e.Notes).HasComment("Lot ile ilgili ek notlar.");
        });

        modelBuilder.CommentTable<WarehouseStock>(
            "Depo x ürün bazında anlık stok bakiyesi, rezervasyon, yoldaki transfer, kritik stok eşikleri ve hareketli ağırlıklı ortalama maliyet."
        );
        modelBuilder.Entity<WarehouseStock>(entity =>
        {
            entity.Property(e => e.WarehouseId).HasComment("Depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.ProductId).HasComment("Ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.OnHandQuantity).HasComment("Depodaki fiili eldeki stok miktarı (ana birim).");
            entity.Property(e => e.ReservedQuantity).HasComment("Aktif rezervasyonlarla ayrılmış stok miktarı (kullanılabilir = OnHand - Reserved).");
            entity.Property(e => e.InTransitInQuantity).HasComment("2 adımlı transferlerle bu depoya doğru yolda olan (henüz teslim alınmamış) miktar.");
            entity.Property(e => e.MinStockLevel).HasComment("Kritik/minimum stok uyarı eşiği.");
            entity.Property(e => e.MaxStockLevel).HasComment("Maksimum stok seviyesi eşiği.");
            entity.Property(e => e.AverageUnitCost).HasComment("Hareketli ağırlıklı ortalama birim maliyet.");
        });

        modelBuilder.CommentTable<StockVoucher>(
            "Çok satırlı stok fişleri (giriş, çıkış, depolar arası 1/2 adımlı transfer, sayım/düzeltme ve açılış fişi)."
        );
        modelBuilder.Entity<StockVoucher>(entity =>
        {
            entity.Property(e => e.VoucherNumber).HasComment("Otomatik numaralı fiş kodu (örn. GMY-2026-000001, TRF-2026-000001).");
            entity.Property(e => e.VoucherType).HasComment("Fiş türü (0: Giriş / Receipt, 1: Çıkış / Issue, 2: Transfer / Transfer, 3: Düzeltme / Adjustment, 4: Açılış / Opening).");
            entity.Property(e => e.Status).HasComment("Fiş durumu (0: Taslak / Draft, 1: Yolda / InTransit, 2: İşlendi / Posted, 3: İptal Edildi / Cancelled).");
            entity.Property(e => e.WarehouseId).HasComment("Ana/kaynak depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.TargetWarehouseId).HasComment("Transfer fişlerinde hedef depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.AutoReceive).HasComment("Transferin tek adımda otomatik teslim alınıp alınmayacağı (false ise 2 adımlı InTransit akışı).");
            entity.Property(e => e.VoucherDate).HasComment("Fiş belge tarihi (UTC).");
            entity.Property(e => e.ReasonCode).HasComment("Düzeltme/hareket neden kodu (örn. SAYIM, FIRE, HASAR).");
            entity.Property(e => e.ReferenceDocument).HasComment("Harici veya ilişkili belge numarası referansı.");
            entity.Property(e => e.Notes).HasComment("Fiş açıklaması/notları.");
            entity.Property(e => e.DispatchedAt).HasComment("2 adımlı transferde kaynak depodan sevk zamanı (UTC).");
            entity.Property(e => e.PostedAt).HasComment("Fişin stok defterine kesin işlendiği zaman (UTC).");
            entity.Property(e => e.CancelledAt).HasComment("Fişin iptal edildiği zaman (UTC).");
            entity.Property(e => e.CancellationReason).HasComment("İptal gerekçesi.");
        });

        modelBuilder.CommentTable<StockVoucherLine>(
            "Stok fişi satırları; ürün, miktar, maliyet, lokasyon, lot/SKT ve seri numaralarını taşır."
        );
        modelBuilder.Entity<StockVoucherLine>(entity =>
        {
            entity.Property(e => e.StockVoucherId).HasComment("Bağlı stok fişi kimliği (inventory.stock_vouchers.Id).");
            entity.Property(e => e.LineNumber).HasComment("Fiş içindeki sıra numarası.");
            entity.Property(e => e.ProductId).HasComment("Ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.UnitCode).HasComment("Hareket birimi kodu (system.unit_codes.Code).");
            entity.Property(e => e.Quantity).HasComment("Fiş satır miktarı (belirtilen birim cinsinden).");
            entity.Property(e => e.ReceivedQuantity).HasComment("2 adımlı transferde hedef depoda teslim alınan miktar.");
            entity.Property(e => e.UnitCost).HasComment("Satır birim maliyeti.");
            entity.Property(e => e.LocationId).HasComment("Kaynak/işlem lokasyon kimliği (inventory.warehouse_locations.Id).");
            entity.Property(e => e.TargetLocationId).HasComment("Transferde hedef lokasyon kimliği (inventory.warehouse_locations.Id).");
            entity.Property(e => e.LotNumber).HasComment("Lot takipli ürünlerde parti/lot numarası.");
            entity.Property(e => e.ExpiryDate).HasComment("Lot takipli ürünlerde son kullanma tarihi (SKT).");
            entity.Property(e => e.SerialNumbersJson).HasComment("Seri takipli ürünlerde işlenen seri numaraları listesi (JSONB dizi).");
            entity.Property(e => e.Notes).HasComment("Satır notu.");
        });

        modelBuilder.CommentTable<StockVoucherSequence>(
            "Stok fiş türleri için yıl ve ön ek bazlı atomik sıra numarası sayaç tablosu."
        );
        modelBuilder.Entity<StockVoucherSequence>(entity =>
        {
            entity.Property(e => e.Prefix).HasComment("Fiş numara ön eki (örn. GMY, CMY, TRF, DUZ, ACL).");
            entity.Property(e => e.Year).HasComment("Sayacın ait olduğu takvim yılı.");
            entity.Property(e => e.LastValue).HasComment("En son üretilen sıra numarası.");
        });

        modelBuilder.CommentTable<StockCount>(
            "Depo fiili sayım oturumları; onaylandığında farklar için otomatik düzeltme fişi (SAYIM) oluşturulur."
        );
        modelBuilder.Entity<StockCount>(entity =>
        {
            entity.Property(e => e.CountNumber).HasComment("Benzersiz sayım numarası.");
            entity.Property(e => e.WarehouseId).HasComment("Sayımın yapıldığı depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.Status).HasComment("Sayım durumu (0: Taslak / Draft, 1: Sayılıyor / Counting, 2: Onaylandı-İşlendi / Posted, 3: İptal Edildi / Cancelled).");
            entity.Property(e => e.CountDate).HasComment("Sayım tarihi (UTC).");
            entity.Property(e => e.Notes).HasComment("Sayım açıklaması/notları.");
            entity.Property(e => e.AdjustmentVoucherId).HasComment("Sayım farkı varsa otomatik üretilen düzeltme fişi kimliği (inventory.stock_vouchers.Id).");
            entity.Property(e => e.StartedAt).HasComment("Sayım girişinin başladığı zaman (UTC).");
            entity.Property(e => e.PostedAt).HasComment("Sayımın onaylanıp farkların işlendiği zaman (UTC).");
            entity.Property(e => e.CancelledAt).HasComment("Sayımın iptal edildiği zaman (UTC).");
            entity.Property(e => e.CancellationReason).HasComment("İptal gerekçesi.");
        });

        modelBuilder.CommentTable<StockCountLine>(
            "Stok sayım satırları; sistem bakiye snapshot'ı, sayılan miktar ve birim maliyeti tutar."
        );
        modelBuilder.Entity<StockCountLine>(entity =>
        {
            entity.Property(e => e.StockCountId).HasComment("Bağlı sayım kimliği (inventory.stock_counts.Id).");
            entity.Property(e => e.LineNumber).HasComment("Sayım içindeki sıra numarası.");
            entity.Property(e => e.ProductId).HasComment("Ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.SystemQuantity).HasComment("Sayım başlatıldığında sistemde görünen bakiye (snapshot).");
            entity.Property(e => e.CountedQuantity).HasComment("Depoda fiilen sayılan miktar (fark = Counted - System).");
            entity.Property(e => e.UnitCost).HasComment("Sayım anındaki ortalama birim maliyet.");
            entity.Property(e => e.Notes).HasComment("Satır notu.");
        });

        modelBuilder.CommentTable<StockReservation>(
            "Sipariş/teklif/iş emri için depo stoklarını geçici olarak ayıran rezervasyon kayıtları."
        );
        modelBuilder.Entity<StockReservation>(entity =>
        {
            entity.Property(e => e.WarehouseId).HasComment("Rezerve edilen depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.ProductId).HasComment("Rezerve edilen ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.Quantity).HasComment("Rezerve edilen miktar (ana birim).");
            entity.Property(e => e.Status).HasComment("Rezervasyon durumu (0: Aktif / Active, 1: Tüketildi / Consumed, 2: Serbest Bırakıldı / Released, 3: Süresi Doldu / Expired).");
            entity.Property(e => e.ReferenceType).HasComment("Kaynak belge tipi (örn. Order, Quotation).");
            entity.Property(e => e.ReferenceId).HasComment("Kaynak belgenin kimliği (UUID).");
            entity.Property(e => e.ReferenceNumber).HasComment("Kaynak belgenin okunabilir numarası.");
            entity.Property(e => e.ExpiresAt).HasComment("Rezervasyonun otomatik düşeceği son geçerlilik zamanı (UTC).");
            entity.Property(e => e.ResolvedAt).HasComment("Tüketilme, serbest bırakılma veya süre dolum zamanı (UTC).");
            entity.Property(e => e.Notes).HasComment("Rezervasyon notu.");
        });

        modelBuilder.CommentTable<StockMovement>(
            "Sadece ekleme (append-only) prensibiyle tutulan resmi stok hareket defteri; tüm giriş, çıkış, iade, transfer ve düzeltmelerin denetim izidir."
        );
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.Property(e => e.ProductId).HasComment("Ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.WarehouseId).HasComment("Hareketin gerçekleştiği depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.CounterWarehouseId).HasComment("Transfer hareketlerinde karşı depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.LocationId).HasComment("Lokasyon takipli depolarda raf/göz kimliği (inventory.warehouse_locations.Id).");
            entity.Property(e => e.LotId).HasComment("Lot takipli ürünlerde parti kimliği (inventory.stock_lots.Id).");
            entity.Property(e => e.VoucherId).HasComment("Stok fişinden kaynaklandıysa fiş kimliği (inventory.stock_vouchers.Id).");
            entity.Property(e => e.SerialNumber).HasComment("Seri takipli üründe ilgili seri numarası.");
            entity.Property(e => e.MovementType).HasComment("Hareket türü (0: Alış / Purchase, 1: Satış / Sale, 2: Müşteriden İade / ReturnFromCustomer, 3: Tedarikçiye İade / ReturnToSupplier, 4: Düzeltme / Adjustment, 5: Transfer / Transfer, 6: Açılış / Opening).");
            entity.Property(e => e.Quantity).HasComment("Ana birim cinsinden işaretli miktar (+ giriş, - çıkış).");
            entity.Property(e => e.UnitCode).HasComment("Belge satırında kullanılan birim kodu.");
            entity.Property(e => e.UnitQuantity).HasComment("Belge satırındaki orijinal birim miktarı.");
            entity.Property(e => e.UnitCost).HasComment("Hareket birim maliyeti.");
            entity.Property(e => e.BalanceAfter).HasComment("Bu hareket sonrası ilgili depodaki ürün bakiyesi.");
            entity.Property(e => e.ReasonCode).HasComment("Varsa neden kodu (örn. SAYIM, FIRE).");
            entity.Property(e => e.ReferenceDocument).HasComment("Fatura, irsaliye veya fiş belge numarası.");
            entity.Property(e => e.SourceType).HasComment("Kaynağın türü (örn. Invoice, Despatch, CommercialReceipt, Voucher).");
            entity.Property(e => e.SourceId).HasComment("Kaynak belgenin benzersiz kimliği (çift stok kaydını önlemek için tekillik anahtarında kullanılır).");
            entity.Property(e => e.MovedAt).HasComment("Hareketin geçerli olduğu tarih/saat (UTC).");
            entity.Property(e => e.Notes).HasComment("Hareket açıklaması.");
        });

        modelBuilder.CommentTable<StockDocument>(
            "Finance modülünden Outbox/Inbox üzerinden gelen fatura, irsaliye ve ticari fişlerin stok modülündeki idempotent işlenme kaydı."
        );
        modelBuilder.Entity<StockDocument>(entity =>
        {
            entity.Property(e => e.SourceType).HasComment("Kaynak belge tipi (örn. Invoice, Despatch, CommercialReceipt).");
            entity.Property(e => e.SourceId).HasComment("Finance modülündeki kaynak belgenin kimliği (UUID).");
            entity.Property(e => e.Reference).HasComment("Kaynak belgenin numarası.");
            entity.Property(e => e.MovementType).HasComment("Uygulanan stok hareket türü (0: Alış / Purchase, 1: Satış / Sale, 2: Müşteriden İade / ReturnFromCustomer, 3: Tedarikçiye İade / ReturnToSupplier, 4: Düzeltme / Adjustment, 5: Transfer / Transfer, 6: Açılış / Opening).");
            entity.Property(e => e.Status).HasComment("Stok işleme durumu (0: İşlendi / Posted, 1: Mahsup Ediliyor / SettingOff, 2: İptal Edildi / Cancelled, 3: İrsaliyelerle Karşılandı / CoveredByDespatches).");
            entity.Property(e => e.DefaultWarehouseId).HasComment("Belge başlığından gelen varsayılan depo kimliği (inventory.warehouses.Id).");
            entity.Property(e => e.MovedAt).HasComment("Stok hareket tarihi (UTC).");
            entity.Property(e => e.LinesJson).HasComment("İşlenen belge ürün satırları özeti (JSONB).");
            entity.Property(e => e.WarningsJson).HasComment("İşleme sırasında oluşan uyarılar (örn. negatif stok uyarısı; JSONB).");
        });

        modelBuilder.CommentTable<BarcodeSequence>(
            "Otomatik iç barkod üretimi için semboloji ve önek bazlı sıra numarası sayaç tablosu."
        );
        modelBuilder.Entity<BarcodeSequence>(entity =>
        {
            entity.Property(e => e.Symbology).HasComment("Barkod semboloji tipi (0: Diğer / Other, 1: EAN-13, 2: EAN-8, 3: UPC-A, 4: Code128, 5: Code39, 6: ITF-14, 7: QR Code, 8: DataMatrix).");
            entity.Property(e => e.Prefix).HasComment("Barkod seri ön eki (örn. şirket EAN-13 öneki).");
            entity.Property(e => e.LastValue).HasComment("En son üretilen ardışık numara.");
        });

        modelBuilder.CommentTable<BranchSnapshot>(
            "TenantManagement şube kartlarının Inventory modülündeki eventual read-model kopyası (sıralama/filtreleme için)."
        );
        modelBuilder.Entity<BranchSnapshot>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Şube kodu (master.branches.Code kopyası).");
            entity.Property(e => e.Name).HasComment("Şube adı (master.branches.Name kopyası).");
            entity.Property(e => e.IsDefault).HasComment("Şirketin varsayılan şubesi olup olmadığı.");
            entity.Property(e => e.IsActive).HasComment("Şubenin aktif olup olmadığı.");
            entity.Property(e => e.Version).HasComment("Eski olayların yeni veriyi ezmesini önleyen sürüm numarası.");
        });

        modelBuilder.CommentTable<SerialInventory>(
            "Seri numarası takipli ürünlerin tekil bazda depo, lokasyon, lot ve yaşam döngüsü durumu tablosu."
        );
        modelBuilder.Entity<SerialInventory>(entity =>
        {
            entity.Property(e => e.ProductId).HasComment("Ürün kimliği (inventory.products.Id).");
            entity.Property(e => e.WarehouseId).HasComment("Serinin şu an bulunduğu depo kimliği (inventory.warehouses.Id); satıldıysa NULL olabilir.");
            entity.Property(e => e.LocationId).HasComment("Bulunduğu lokasyon kimliği (inventory.warehouse_locations.Id).");
            entity.Property(e => e.LotId).HasComment("Varsa bağlı olduğu lot kimliği (inventory.stock_lots.Id).");
            entity.Property(e => e.SerialNumber).HasComment("Şirket içinde benzersiz tekil seri numarası.");
            entity.Property(e => e.Status).HasComment("Seri durumu (0: Müsait / Available, 1: Rezerve-Yolda / Reserved, 2: Satıldı / Sold, 3: İade Edildi / Returned, 4: Hasarlı / Damaged).");
        });
    }
}
