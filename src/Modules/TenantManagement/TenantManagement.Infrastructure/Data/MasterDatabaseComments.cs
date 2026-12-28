using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Infrastructure.Data;

internal static class MasterDatabaseComments
{
    public static void ApplyMasterDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<Tenant>(
            "Platformdaki kiracı (abone müşteri/organizasyon) tanımları, abonelik planı, kota üst sınırları ve lisans yaşam döngüsü bilgileri."
        );
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Kiracı organizasyonun görünen adı.");
            entity.Property(e => e.Subdomain).HasComment("Kiracıya özel alt alan adı (benzersiz; örn. firma.aydogerp.com).");
            entity.Property(e => e.CustomDomain).HasComment("Varsa kiracının tanımladığı özel alan adı (benzersiz).");
            entity.Property(e => e.Plan).HasComment("Abonelik plan kodu (örn. Basic, Pro, Enterprise).");
            entity.Property(e => e.IsActive).HasComment("Kiracının sistem genelinde aktif olup olmadığı (false ise erişim kapalı).");
            entity.Property(e => e.UserLimitOverride).HasComment("Plan varsayılanını ezen özel maksimum kullanıcı sayısı; NULL ise plan limiti geçerlidir.");
            entity.Property(e => e.CompanyLimitOverride).HasComment("Plan varsayılanını ezen maksimum şirket sayısı; NULL ise plan limiti geçerlidir.");
            entity.Property(e => e.StorageQuotaMbOverride).HasComment("Plan varsayılanını ezen depolama kotası (MB); NULL ise plan limiti geçerlidir.");
            entity.Property(e => e.MonthlyEInvoiceLimitOverride).HasComment("Plan varsayılanını ezen aylık e-belge kotası; NULL ise plan limiti geçerlidir.");
            entity.Property(e => e.LicenseStatus).HasComment("Lisans durumu (0: Deneme / Trial, 1: Aktif / Active, 2: Ek Süre / GracePeriod, 3: Süresi Doldu / Expired, 4: Askıda / Suspended).");
            entity.Property(e => e.LicenseStartsAt).HasComment("Aktif lisans döneminin başlangıç zamanı (UTC).");
            entity.Property(e => e.LicenseEndsAt).HasComment("Aktif lisans döneminin bitiş zamanı (UTC).");
            entity.Property(e => e.TrialEndsAt).HasComment("Deneme süresinin bitiş zamanı (UTC).");
            entity.Property(e => e.GracePeriodDays).HasComment("Lisans bitişinden sonra tanınan ek kullanım süresi (gün).");
            entity.Property(e => e.SuspensionReason).HasComment("Kiracı askıya alındıysa yönetici tarafından girilen gerekçe.");
        });

        modelBuilder.CommentTable<TenantBillingProfile>(
            "Kiracının abonelik faturalandırması için kullanılan resmi unvan, vergi, e-fatura ve iletişim profili (1-1 tenants ilişkisi)."
        );
        modelBuilder.Entity<TenantBillingProfile>(entity =>
        {
            entity.Property(e => e.TenantId).HasComment("Bağlı kiracı kimliği (master.tenants.Id; birincil anahtar).");
            entity.Property(e => e.LegalTitle).HasComment("Fatura kesilecek resmi ticari unvan veya ad-soyad.");
            entity.Property(e => e.CustomerType).HasComment("Müşteri tipi (0: Kurumsal / Corporate, 1: Bireysel / Individual).");
            entity.Property(e => e.TaxNumber).HasComment("Vergi kimlik numarası (VKN) veya T.C. kimlik numarası (TCKN).");
            entity.Property(e => e.TaxOffice).HasComment("Bağlı bulunulan vergi dairesi adı.");
            entity.Property(e => e.MersisNo).HasComment("MERSİS numarası.");
            entity.Property(e => e.TradeRegisterNo).HasComment("Ticaret sicil numarası.");
            entity.Property(e => e.IsEInvoiceTaxpayer).HasComment("Kiracının GİB e-Fatura mükellefi olup olmadığı.");
            entity.Property(e => e.EInvoiceAlias).HasComment("E-Fatura posta kutusu (PK) etiketi.");
            entity.Property(e => e.Country).HasComment("Fatura adresi ülkesi.");
            entity.Property(e => e.CityId).HasComment("İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı).");
            entity.Property(e => e.DistrictId).HasComment("İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı).");
            entity.Property(e => e.PostalCode).HasComment("Fatura adresi posta kodu.");
            entity.Property(e => e.AddressLine).HasComment("Açık fatura adresi.");
            entity.Property(e => e.ContactName).HasComment("Faturalandırma iletişim kişisi adı soyadı.");
            entity.Property(e => e.BillingEmail).HasComment("Abonelik faturalarının gönderileceği e-posta adresi.");
            entity.Property(e => e.Phone).HasComment("Faturalandırma iletişim telefon numarası.");
            entity.Property(e => e.BillingCycle).HasComment("Faturalama dönemi (0: Aylık / Monthly, 1: Yıllık / Yearly, 2: Özel / Custom).");
            entity.Property(e => e.BillingCurrency).HasComment("Faturalama para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.ContractNo).HasComment("Varsa abonelik sözleşme numarası.");
            entity.Property(e => e.AdminNotes).HasComment("Platform yöneticilerinin tuttuğu iç notlar.");
        });

        modelBuilder.CommentTable<TenantFeature>(
            "Kiracı bazlı modül/özellik açma-kapama (feature flag) ayarları; plan varsayılanlarını ezmek için kullanılır."
        );
        modelBuilder.Entity<TenantFeature>(entity =>
        {
            entity.Property(e => e.FeatureKey).HasComment("Özellik veya modül anahtarı (örn. module.finance, module.inventory.serial_tracking).");
            entity.Property(e => e.IsEnabled).HasComment("Özelliğin bu kiracı için açık (true) veya kapalı (false) olduğu bilgisi.");
            entity.Property(e => e.UpdatedBy).HasComment("Ayarı son güncelleyen yönetici e-posta/kimlik bilgisi.");
        });

        modelBuilder.CommentTable<TenantLicenseEvent>(
            "Kiracı lisans, plan, kota ve durum değişikliklerinin denetim (audit) geçmişi."
        );
        modelBuilder.Entity<TenantLicenseEvent>(entity =>
        {
            entity.Property(e => e.EventType).HasComment("Olay tipi kodu (örn. PlanChanged, LicenseExtended, Suspended).");
            entity.Property(e => e.Summary).HasComment("Olayın kısa okunabilir özeti.");
            entity.Property(e => e.OldValue).HasComment("Değişiklik öncesi değer.");
            entity.Property(e => e.NewValue).HasComment("Değişiklik sonrası değer.");
            entity.Property(e => e.Note).HasComment("İşlemle ilgili ek açıklama veya gerekçe.");
            entity.Property(e => e.PerformedByUserId).HasComment("İşlemi yapan kullanıcı kimliği (master.users.Id referansı).");
        });

        modelBuilder.CommentTable<TenantBillingRecord>(
            "Platformun kiracıya kestiği abonelik dönem faturaları ve tahsilat/ödeme kayıtları."
        );
        modelBuilder.Entity<TenantBillingRecord>(entity =>
        {
            entity.Property(e => e.PeriodStart).HasComment("Faturalanan abonelik döneminin başlangıç tarihi (UTC).");
            entity.Property(e => e.PeriodEnd).HasComment("Faturalanan abonelik döneminin bitiş tarihi (UTC).");
            entity.Property(e => e.Amount).HasComment("KDV hariç abonelik tutarı.");
            entity.Property(e => e.VatRate).HasComment("Uygulanan KDV oranı (%).");
            entity.Property(e => e.TotalAmount).HasComment("KDV dahil toplam abonelik tutarı.");
            entity.Property(e => e.Currency).HasComment("Para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.PaymentStatus).HasComment("Ödeme durumu (0: Bekliyor / Pending, 1: Ödendi / Paid, 2: Gecikmiş / Overdue, 3: Feragat Edildi / Waived).");
            entity.Property(e => e.PaymentMethod).HasComment("Ödeme yöntemi (0: Havale/EFT / BankTransfer, 1: Kredi Kartı / CreditCard, 2: Nakit / Cash, 3: Ücretsiz-Demo / CompOrDemo).");
            entity.Property(e => e.PaidAt).HasComment("Ödemenin tahsil edildiği zaman (UTC).");
            entity.Property(e => e.InvoiceNumber).HasComment("Kesilen abonelik faturasının numarası.");
            entity.Property(e => e.Ettn).HasComment("E-Fatura/E-Arşiv evrensel tekil tanımlama numarası (ETTN).");
            entity.Property(e => e.Notes).HasComment("Fatura veya ödeme ile ilgili ek notlar.");
            entity.Property(e => e.CreatedByUserId).HasComment("Kaydı oluşturan kullanıcı kimliği (master.users.Id referansı).");
        });

        modelBuilder.CommentTable<Company>(
            "Bir kiracıya bağlı yasal şirket/firma kartları; ERP içindeki operasyonel veriler TenantId + CompanyId ile şirket bazında izole edilir."
        );
        modelBuilder.Entity<Company>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Şirketin resmi tam unvanı.");
            entity.Property(e => e.ShortName).HasComment("Arayüzde kullanılan kısa firma adı.");
            entity.Property(e => e.CompanyType).HasComment("Şirket tipi (0: Tüzel/Kurumsal / Corporate, 1: Şahıs/Bireysel / Individual).");
            entity.Property(e => e.Status).HasComment("Şirket durumu (0: Aktif / Active, 1: Askıda / Suspended).");
            entity.Property(e => e.IsDefault).HasComment("Kiracının varsayılan şirketi olup olmadığı (kiracı başına en fazla 1 adet true).");
            entity.Property(e => e.TradeRegisterNo).HasComment("Ticaret sicil numarası.");
            entity.Property(e => e.TradeRegisterTitle).HasComment("Ticaret sicil gazetesindeki resmi unvan.");
            entity.Property(e => e.MersisNo).HasComment("MERSİS numarası.");
            entity.Property(e => e.TapdkNo).HasComment("Varsa TAPDK belge numarası.");
            entity.Property(e => e.EstablishmentDate).HasComment("Şirket kuruluş tarihi.");
            entity.Property(e => e.Currency).HasComment("Şirketin ana muhasebe para birimi ISO 4217 kodu (örn. TRY).");
            entity.Property(e => e.Capital).HasComment("Şirketin ödenmiş/kayıtlı sermaye tutarı.");
            entity.Property(e => e.TaxNumber).HasComment("Vergi kimlik numarası (VKN) veya şahıs firmasında TCKN.");
            entity.Property(e => e.TaxOffice).HasComment("Şirketin bağlı olduğu vergi dairesi adı.");
            entity.Property(e => e.HeadquartersAddress).HasComment("Şirket merkez adresi (ticaret sicil adresi).");
            entity.Property(e => e.CityId).HasComment("İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı).");
            entity.Property(e => e.DistrictId).HasComment("İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı).");
            entity.Property(e => e.AddressLine).HasComment("Yazışma / açık adres satırı.");
            entity.Property(e => e.Email).HasComment("Şirket iletişim e-posta adresi.");
            entity.Property(e => e.Phone).HasComment("Şirket telefon numarası.");
            entity.Property(e => e.Fax).HasComment("Şirket faks numarası.");
            entity.Property(e => e.Website).HasComment("Şirket web sitesi adresi.");
        });

        modelBuilder.CommentTable<Branch>(
            "Şirketlere bağlı şube / işyeri kartları. Operasyonel veriler TenantId + CompanyId + BranchId ile şube bazında izole edilir."
        );
        modelBuilder.Entity<Branch>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Şirket içinde benzersiz şube kodu (örn. MERKEZ, IST-01).");
            entity.Property(e => e.Name).HasComment("Şube veya işyerinin görünen adı.");
            entity.Property(e => e.Type).HasComment("Şube türü (0: Merkez / Headquarters, 1: Şube / Branch, 2: Mağaza / Store, 3: Fabrika / Factory, 4: Ofis / Office, 5: Bayi / Dealer).");
            entity.Property(e => e.Status).HasComment("Şube durumu (0: Aktif / Active, 1: Pasif / Passive).");
            entity.Property(e => e.IsDefault).HasComment("Şirketin varsayılan şubesi olup olmadığı (şirket başına en fazla 1 adet true).");
            entity.Property(e => e.CityId).HasComment("İl kimliği (AppDb system.cities.Id referansı; veritabanları arası gevşek bağlı).");
            entity.Property(e => e.DistrictId).HasComment("İlçe kimliği (AppDb system.districts.Id referansı; veritabanları arası gevşek bağlı).");
            entity.Property(e => e.AddressLine).HasComment("Şubenin açık adresi.");
            entity.Property(e => e.Phone).HasComment("Şube telefon numarası.");
            entity.Property(e => e.Email).HasComment("Şube e-posta adresi.");
            entity.Property(e => e.ManagerName).HasComment("Şube sorumlusu / müdür adı.");
            entity.Property(e => e.DefaultCashAccountId).HasComment("Şubeye bağlı varsayılan nakit kasa kimliği (AppDb finance.financial_accounts.Id; gevşek bağlı).");
            entity.Property(e => e.Version).HasComment("Outbox/Inbox snapshot senkronizasyonu için artan sürüm numarası.");
        });

        modelBuilder.CommentTable<CompanyEInvoiceSettings>(
            "Şirket bazlı e-Fatura / e-Arşiv / e-İrsaliye özel entegratör bağlantı ve şifreli kimlik bilgileri."
        );
        modelBuilder.Entity<CompanyEInvoiceSettings>(entity =>
        {
            entity.Property(e => e.Provider).HasComment("E-Belge özel entegratörü (1: MySoft, 2: Bien, 3: AydoganGateway).");
            entity.Property(e => e.Username).HasComment("Entegratör servis kullanıcı adı.");
            entity.Property(e => e.EncryptedPassword).HasComment("Uygulama şifrelemesi ile saklanan entegratör servis parolası/API anahtarı.");
            entity.Property(e => e.ConnectorGuid).HasComment("Varsa entegratör konnektör veya şube GUID tanımlayıcısı.");
            entity.Property(e => e.IsTestMode).HasComment("Test/sandbox ortamına bağlanılıp bağlanılmadığı.");
            entity.Property(e => e.IsActive).HasComment("E-Belge entegrasyon ayarının aktif olup olmadığı.");
            entity.Property(e => e.UpdatedByUserId).HasComment("Ayarı son güncelleyen kullanıcı kimliği (master.users.Id referansı).");
        });

        modelBuilder.CommentTable<NavigationGroup>(
            "Platform genelindeki ERP yan menü üst modül gruplarının küresel kataloğu (örn. Finans, Satış & Belgeler, Stok & Depo)."
        );
        modelBuilder.Entity<NavigationGroup>(entity =>
        {
            entity.Property(e => e.Key).HasComment("Modül grubunun benzersiz teknik anahtarı (birincil anahtar; örn. finance, sales_documents).");
            entity.Property(e => e.Name).HasComment("Modül grubunun ERP menüsünde görünen Türkçe başlığı.");
            entity.Property(e => e.Icon).HasComment("Arayüzde kullanılan ikon tanımlayıcısı (örn. wallet, package).");
            entity.Property(e => e.DisplayOrder).HasComment("Yan menüde üstten alta sıralama önceliği (küçükten büyüğe).");
            entity.Property(e => e.IsVisible).HasComment("Modül grubunun küresel olarak görünür olup olmadığı (false ise tüm kiracılarda gizlenir).");
            entity.Property(e => e.UpdatedAt).HasComment("Kaydın son güncellenme zamanı (UTC).");
            entity.Property(e => e.UpdatedBy).HasComment("Kaydı son güncelleyen yönetici e-posta/kimlik bilgisi.");
        });

        modelBuilder.CommentTable<NavigationModule>(
            "ERP yan menüsündeki alt modül (ekran/sayfa) öğelerinin küresel kataloğu; bağlı olduğu grup, sıra, görünürlük, lisans ve yetki gereksinimlerini tutar."
        );
        modelBuilder.Entity<NavigationModule>(entity =>
        {
            entity.Property(e => e.Key).HasComment("Alt modülün benzersiz teknik anahtarı (birincil anahtar; örn. documents.despatches, finance.accounts).");
            entity.Property(e => e.GroupKey).HasComment("Alt modülün varsayılan olarak bağlı olduğu üst menü grubu anahtarı (master.navigation_groups.Key referansı).");
            entity.Property(e => e.Name).HasComment("Alt modülün ERP menüsünde görünen Türkçe başlığı.");
            entity.Property(e => e.Route).HasComment("Arayüz yönlendirme (SPA route) yolu (örn. /app/despatches).");
            entity.Property(e => e.Icon).HasComment("Arayüzde kullanılan ikon tanımlayıcısı.");
            entity.Property(e => e.DisplayOrder).HasComment("Üst grup içindeki sıralama önceliği (küçükten büyüğe).");
            entity.Property(e => e.IsVisible).HasComment("Alt modülün küresel varsayılan görünürlük durumu.");
            entity.Property(e => e.RequiredFeatureKey).HasComment("Menü öğesinin görünmesi için kiracıda açık olması gereken lisanslı özellik anahtarı; NULL ise her planda açıktır.");
            entity.Property(e => e.RequiredPermission).HasComment("Menü öğesinin görünmesi için kullanıcının sahip olması gereken yetki kodu; NULL ise tüm kiracı kullanıcıları görebilir.");
            entity.Property(e => e.UpdatedAt).HasComment("Kaydın son güncellenme zamanı (UTC).");
            entity.Property(e => e.UpdatedBy).HasComment("Kaydı son güncelleyen yönetici e-posta/kimlik bilgisi.");
        });

        modelBuilder.CommentTable<TenantNavigationOverride>(
            "Küresel ERP menü kataloğunun belirli bir kiracı için geçersiz kılınan (görünürlük, sıra veya üst grup) sapma kayıtları."
        );
        modelBuilder.Entity<TenantNavigationOverride>(entity =>
        {
            entity.Property(e => e.TenantId).HasComment("Geçersiz kılmanın ait olduğu kiracı kimliği (master.tenants.Id referansı).");
            entity.Property(e => e.ModuleKey).HasComment("Geçersiz kılınan alt modül anahtarı (master.navigation_modules.Key referansı).");
            entity.Property(e => e.IsVisible).HasComment("Kiracıya özel görünürlük geçersiz kılması; NULL ise küresel katalog değeri kullanılır.");
            entity.Property(e => e.DisplayOrder).HasComment("Kiracıya özel sıralama geçersiz kılması; NULL ise küresel katalog değeri kullanılır.");
            entity.Property(e => e.GroupKey).HasComment("Kiracıya özel üst grup taşıma anahtarı; NULL ise küresel katalog grubu kullanılır.");
            entity.Property(e => e.UpdatedAt).HasComment("Kaydın son güncellenme zamanı (UTC).");
            entity.Property(e => e.UpdatedBy).HasComment("Kaydı son güncelleyen yönetici e-posta/kimlik bilgisi.");
        });
    }
}
