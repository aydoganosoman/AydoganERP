using BuildingBlocks.Infrastructure.Data;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Infrastructure.Data;

internal static class CompanySettingsDatabaseComments
{
    public static void ApplyCompanySettingsDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<CompanyBankAccount>(
            "Şirketin fatura/tahsilat çıktılarında ve finans tanımlarında kullanılan kendi banka IBAN hesapları."
        );
        modelBuilder.Entity<CompanyBankAccount>(entity =>
        {
            entity.Property(e => e.BankName).HasComment("Banka adı.");
            entity.Property(e => e.BranchName).HasComment("Şube adı.");
            entity.Property(e => e.AccountNo).HasComment("Banka hesap numarası.");
            entity.Property(e => e.AccountName).HasComment("Hesabın tanımlayıcı adı/etiketi.");
            entity.Property(e => e.Iban).HasComment("Uluslararası banka hesap numarası (IBAN; şirket içinde benzersiz).");
            entity.Property(e => e.SwiftCode).HasComment("Döviz/uluslararası transferler için SWIFT/BIC kodu.");
            entity.Property(e => e.Currency).HasComment("Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.IsActive).HasComment("Hesabın aktif/kullanımda olup olmadığı.");
        });

        modelBuilder.CommentTable<DocumentSeries>(
            "Şirketin e-Fatura, e-Arşiv, e-İrsaliye gibi belgeler için kullandığı 3 harfli seri ön ek tanımları."
        );
        modelBuilder.Entity<DocumentSeries>(entity =>
        {
            entity.Property(e => e.DocumentType).HasComment("Belge türü (0: E-Fatura / EInvoice, 1: E-Arşiv / EArchive, 2: E-İrsaliye / EWaybill, 3: E-Müstahsil / EProducer, 4: E-Serbest Meslek / ESelfEmployment).");
            entity.Property(e => e.Prefix).HasComment("3 karakterlik sabit belge seri ön eki (örn. ABC, EAR).");
            entity.Property(e => e.IsDefault).HasComment("İlgili belge türü için varsayılan seri olup olmadığı.");
            entity.Property(e => e.IsActive).HasComment("Serinin yeni belge numaralamasında kullanılabilir olup olmadığı.");
        });

        modelBuilder.CommentTable<DocumentSeriesCounter>(
            "Belge serilerinin yıl bazlı atomik sıra numarası sayaç tablosu."
        );
        modelBuilder.Entity<DocumentSeriesCounter>(entity =>
        {
            entity.Property(e => e.SeriesId).HasComment("Bağlı belge serisi kimliği (company_settings.document_series.Id).");
            entity.Property(e => e.Year).HasComment("Sayacın ait olduğu takvim yılı.");
            entity.Property(e => e.StartNumber).HasComment("Serinin yıl içinde başlayacağı ilk numara (varsayılan 1).");
            entity.Property(e => e.LastNumber).HasComment("En son tahsis edilen belge sıra numarası.");
        });

        modelBuilder.CommentTable<CompanyDefaults>(
            "Şirket bazlı operasyonel varsayılanlar (KDV, para birimi, vade, negatif stok politikası, barkod öneki ve firma logosu)."
        );
        modelBuilder.Entity<CompanyDefaults>(entity =>
        {
            entity.Property(e => e.VatRate).HasComment("Yeni ürün ve belgelerde varsayılan KDV oranı (%).");
            entity.Property(e => e.UnitCode).HasComment("Varsayılan ölçü birimi kodu (system.unit_codes.Code referansı; örn. C62).");
            entity.Property(e => e.Currency).HasComment("Varsayılan belge para birimi ISO 4217 kodu (örn. TRY).");
            entity.Property(e => e.InvoiceScenario).HasComment("Varsayılan e-Fatura senaryosu (1: Temel / Basic, 2: Ticari / Commercial).");
            entity.Property(e => e.PriceIncludesVat).HasComment("Varsayılan birim fiyat girişinin KDV dahil olup olmadığı.");
            entity.Property(e => e.SalesDueDays).HasComment("Satış belgeleri için varsayılan ödeme vadesi (gün).");
            entity.Property(e => e.StockFollowsDocuments).HasComment("Kesilen fatura/irsaliye/fişlerin otomatik stok hareketi oluşturup oluşturmayacağı.");
            entity.Property(e => e.NegativeStockPolicy).HasComment("Negatif stok çıkış politikası (0: İzin Ver / Allow, 1: Uyar / Warn, 2: Engelle / Block).");
            entity.Property(e => e.Ean13Prefix).HasComment("Otomatik üretilen iç EAN-13 barkodlar için firma öneki.");
            entity.Property(e => e.LogoObjectKey).HasComment("Şirket logosunun nesne depolamadaki (MinIO/S3) anahtar yolu.");
            entity.Property(e => e.LogoFileName).HasComment("Yüklenen logo dosyasının orijinal adı.");
            entity.Property(e => e.LogoContentType).HasComment("Yüklenen logo dosyasının MIME tipi (örn. image/png).");
        });

        modelBuilder.CommentTable<CompanyVatRate>(
            "Şirket bazında yönetilebilir KDV oranları tablosu (yeni şirkette %0, %1, %10, %20 otomatik tanımlanır)."
        );
        modelBuilder.Entity<CompanyVatRate>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Şirket içinde benzersiz KDV tanım kodu (örn. KDV0, KDV1, KDV10, KDV20).");
            entity.Property(e => e.Name).HasComment("KDV oranı görünen adı (örn. %20 KDV).");
            entity.Property(e => e.Rate).HasComment("KDV yüzdesi (0..100).");
            entity.Property(e => e.OkcDepartmentNo).HasComment("Opsiyonel ÖKC/yazarkasa departman numarası (1..99).");
            entity.Property(e => e.IsDefault).HasComment("Yeni kart ve satırlarda varsayılan KDV oranı olup olmadığı.");
            entity.Property(e => e.IsActive).HasComment("KDV oranının aktif/seçilebilir olup olmadığı.");
            entity.Property(e => e.SortOrder).HasComment("Listeleme sıralama numarası.");
        });

        modelBuilder.CommentTable<CodeCounter>(
            "Stok (SKU) ve cari kart kodları için şirket bazlı atomik sıra numarası sayaç ayarları."
        );
        modelBuilder.Entity<CodeCounter>(entity =>
        {
            entity.Property(e => e.CounterType).HasComment("Sayaç türü (0: Stok/Ürün / Product, 1: Cari / Customer).");
            entity.Property(e => e.Prefix).HasComment("Kod ön eki (örn. STK-, CRI-).");
            entity.Property(e => e.DigitLength).HasComment("Sayısal bölümün sıfır dolgulu hane uzunluğu (1..12).");
            entity.Property(e => e.LastNumber).HasComment("Son kullanılan veya başlangıç öncesi son sıra numarası.");
            entity.Property(e => e.AutoGenerate).HasComment("Yeni kayıtlarda kod boş bırakıldığında otomatik üretilip üretilmeyeceği.");
        });
    }
}
