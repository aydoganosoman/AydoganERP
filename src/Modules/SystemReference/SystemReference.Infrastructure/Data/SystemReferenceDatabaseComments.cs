using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using SystemReference.Domain.Entities;

namespace SystemReference.Infrastructure.Data;

internal static class SystemReferenceDatabaseComments
{
    public static void ApplySystemReferenceDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<City>(
            "Türkiye il referans listesi (tüm kiracılar tarafından ortak okunur)."
        );
        modelBuilder.Entity<City>(entity =>
        {
            entity.Property(e => e.Name).HasComment("İl adı.");
            entity.Property(e => e.PlateCode).HasComment("İlin trafik plaka kodu (benzersiz; örn. 06, 34).");
        });

        modelBuilder.CommentTable<District>(
            "Türkiye ilçe referans listesi (illere bağlı ortak sözlük)."
        );
        modelBuilder.Entity<District>(entity =>
        {
            entity.Property(e => e.CityId).HasComment("Bağlı olduğu il kimliği (system.cities.Id).");
            entity.Property(e => e.Name).HasComment("İlçe adı.");
        });

        modelBuilder.CommentTable<UnitCode>(
            "GİB/UN-ECE uyumlu ölçü birimi kodları kataloğu (örn. C62: Adet, KGM: Kilogram)."
        );
        modelBuilder.Entity<UnitCode>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Uluslararası/GİB birim kodu (birincil anahtar; örn. C62, KGM, LTR).");
            entity.Property(e => e.Name).HasComment("Birim Türkçe adı (örn. Adet, Kilogram, Litre).");
            entity.Property(e => e.SortOrder).HasComment("Listeleme ekranlarındaki görüntüleme sırası.");
        });

        modelBuilder.CommentTable<Currency>(
            "ISO 4217 para birimi referans tablosu."
        );
        modelBuilder.Entity<Currency>(entity =>
        {
            entity.Property(e => e.Code).HasComment("ISO 4217 para birimi kodu (birincil anahtar; örn. TRY, USD, EUR).");
            entity.Property(e => e.Name).HasComment("Para birimi adı.");
            entity.Property(e => e.Symbol).HasComment("Para birimi sembolü (örn. ₺, $, €).");
            entity.Property(e => e.SortOrder).HasComment("Listeleme ekranlarındaki görüntüleme sırası.");
            entity.Property(e => e.IsActive).HasComment("Para biriminin seçilebilir olup olmadığı.");
        });

        modelBuilder.CommentTable<Country>(
            "ISO 3166-1 ülke referans tablosu (tüm kiracılar tarafından ortak okunur)."
        );
        modelBuilder.Entity<Country>(entity =>
        {
            entity.Property(e => e.Code).HasComment("ISO 3166-1 alpha-2 ülke kodu (birincil anahtar; örn. TR, DE, US).");
            entity.Property(e => e.Iso3).HasComment("ISO 3166-1 alpha-3 ülke kodu (örn. TUR, DEU, USA).");
            entity.Property(e => e.NumericCode).HasComment("ISO 3166-1 üç haneli sayısal ülke kodu (örn. 792).");
            entity.Property(e => e.NameTr).HasComment("Ülkenin Türkçe adı.");
            entity.Property(e => e.NameEn).HasComment("Ülkenin İngilizce adı.");
            entity.Property(e => e.SortOrder).HasComment("Listeleme ekranlarındaki görüntüleme sırası.");
            entity.Property(e => e.IsActive).HasComment("Ülkenin seçilebilir olup olmadığı.");
        });

        modelBuilder.CommentTable<Gs1CountryPrefix>(
            "GS1 barkod ülke önek aralıkları (000-999) ve ISO 3166-1 ülke eşleşme tablosu."
        );
        modelBuilder.Entity<Gs1CountryPrefix>(entity =>
        {
            entity.Property(e => e.PrefixStart).HasComment("GS1 3 haneli önek aralığı başlangıcı (0-999).");
            entity.Property(e => e.PrefixEnd).HasComment("GS1 3 haneli önek aralığı bitişi (0-999, >= PrefixStart).");
            entity.Property(e => e.CountryCode).HasComment("Eşleşen ülkenin ISO 3166-1 alpha-2 kodu (system.countries.Code referansı).");
            entity.Property(e => e.Description).HasComment("Önek aralığına ilişkin isteğe bağlı açıklama.");
        });

        modelBuilder.CommentTable<ExchangeRate>(
            "Günlük döviz kurları tablosu (varsayılan kaynak TCMB); fatura, cari ve finans çevrimlerinde kullanılır."
        );
        modelBuilder.Entity<ExchangeRate>(entity =>
        {
            entity.Property(e => e.RateDate).HasComment("Kurun geçerli olduğu tarih (takvim günü).");
            entity.Property(e => e.CurrencyCode).HasComment("Döviz ISO 4217 kodu (system.currencies.Code referansı).");
            entity.Property(e => e.Source).HasComment("Kur kaynağı kodu (örn. TCMB).");
            entity.Property(e => e.Unit).HasComment("Kurun kaç birim döviz için yayınlandığı (genellikle 1; JPY gibi bazı dövizlerde 100).");
            entity.Property(e => e.ForexBuying).HasComment("Döviz alış kuru (TRY karşılığı, Unit birim için).");
            entity.Property(e => e.ForexSelling).HasComment("Döviz satış kuru (TRY karşılığı, Unit birim için).");
            entity.Property(e => e.BanknoteBuying).HasComment("Efektif alış kuru (TRY karşılığı, Unit birim için).");
            entity.Property(e => e.BanknoteSelling).HasComment("Efektif satış kuru (TRY karşılığı, Unit birim için).");
            entity.Property(e => e.FetchedAtUtc).HasComment("Kur bilgisinin dış kaynaktan çekildiği zaman (UTC).");
        });

        modelBuilder.CommentTable<Bank>(
            "Banka, yemek kartı ve ödeme kuruluşu referans kataloğu (TBB/EFT kodları ve POS sağlayıcı bilgileriyle)."
        );
        modelBuilder.Entity<Bank>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Banka veya kuruluş benzersiz kodu (birincil anahtar; örn. TBB/EFT kodu).");
            entity.Property(e => e.Name).HasComment("Banka, yemek kartı veya ödeme kuruluşu adı.");
            entity.Property(e => e.Kind).HasComment("Kuruluş türü (0: Banka / Bank, 1: Yemek Kartı / MealCard, 2: Ödeme Kuruluşu / PaymentInstitution).");
            entity.Property(e => e.AcquirerId).HasComment("Varsa POS/BKM üye işyeri edinici (acquirer) kimliği.");
            entity.Property(e => e.CardNetwork).HasComment("Varsa kart şeması/ağı (örn. Bonus, World, Maximum, Sodexo).");
            entity.Property(e => e.SortOrder).HasComment("Listeleme ekranlarındaki görüntüleme sırası.");
            entity.Property(e => e.IsActive).HasComment("Kaydın aktif/seçilebilir olup olmadığı.");
        });

        modelBuilder.CommentTable<TaxOffice>(
            "GİB vergi dairesi kodları ve il eşleşme referans tablosu."
        );
        modelBuilder.Entity<TaxOffice>(entity =>
        {
            entity.Property(e => e.Code).HasComment("GİB vergi dairesi kodu (birincil anahtar).");
            entity.Property(e => e.Name).HasComment("Vergi dairesi adı.");
            entity.Property(e => e.CityPlateCode).HasComment("Vergi dairesinin bulunduğu ilin plaka kodu.");
            entity.Property(e => e.CityName).HasComment("Vergi dairesinin bulunduğu il adı.");
        });

        modelBuilder.CommentTable<VatExemptionCode>(
            "GİB KDV istisna kodu kataloğu (e-Fatura/e-Arşiv istisna faturaları için)."
        );
        modelBuilder.Entity<VatExemptionCode>(entity =>
        {
            entity.Property(e => e.Code).HasComment("GİB KDV istisna kodu (birincil anahtar; örn. 301, 351).");
            entity.Property(e => e.Group).HasComment("İstisna kodu grubu (örn. Tam İstisna, Kısmi İstisna, İhraç Kayıtlı).");
            entity.Property(e => e.Name).HasComment("İstisna kodunun resmi açıklaması.");
            entity.Property(e => e.SortOrder).HasComment("Listeleme ekranlarındaki görüntüleme sırası.");
        });

        modelBuilder.CommentTable<WithholdingCode>(
            "GİB KDV tevkifat kodu kataloğu (örn. 601, 616) ve varsayılan tevkifat oranları."
        );
        modelBuilder.Entity<WithholdingCode>(entity =>
        {
            entity.Property(e => e.Code).HasComment("GİB tevkifat kodu (birincil anahtar; örn. 601, 612).");
            entity.Property(e => e.Name).HasComment("Tevkifat konusunun resmi açıklaması.");
            entity.Property(e => e.RatePercent).HasComment("Tevkifat oranı yüzde karşılığı (örn. 2/10 için 20.00, 5/10 için 50.00).");
        });
    }
}
