using BuildingBlocks.Infrastructure.Data;
using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Customers.Infrastructure.Data;

internal static class CustomerDatabaseComments
{
    public static void ApplyCustomerDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<Customer>(
            "Cari hesap (müşteri / tedarikçi) ana kartları; vergi, iletişim, merkez adres ve sınıflandırma bilgilerini içerir."
        );
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Şirket içinde benzersiz cari hesap kodu.");
            entity.Property(e => e.CustomerName).HasComment("Carinin tam ticari unvanı veya görünen adı.");
            entity.Property(e => e.Name).HasComment("Şahıs carilerde ad.");
            entity.Property(e => e.SurName).HasComment("Şahıs carilerde soyad.");
            entity.Property(e => e.PartyType).HasComment("Kişilik türü (1: Gerçek Kişi / Individual, 2: Tüzel Kişi / Entity).");
            entity.Property(e => e.Type).HasComment("Cari tipi (0: Müşteri / Customer, 1: Tedarikçi / Supplier, 2: Müşteri ve Tedarikçi / Both).");
            entity.Property(e => e.Status).HasComment("Cari durum (0: Aktif / Active, 1: Pasif / Passive, 2: Blokeli / Blocked).");
            entity.Property(e => e.SalesDueDays).HasComment("Bu cariye kesilen satış faturaları için varsayılan vade (gün).");
            entity.Property(e => e.PurchaseDueDays).HasComment("Bu cariden alınan alış faturaları için varsayılan vade (gün).");
            entity.Property(e => e.CategoryId1).HasComment("1. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).");
            entity.Property(e => e.CategoryId2).HasComment("2. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).");
            entity.Property(e => e.CategoryId3).HasComment("3. cari sınıflandırma kategorisi (shared.categories.Id referansı; modüller arası gevşek bağlı).");
            entity.Property(e => e.PriceListId).HasComment("Carinin varsayılan fiyat listesi kimliği (inventory.price_lists.Id referansı; modüller arası gevşek bağlı).");

            entity.ComplexProperty(e => e.TaxInfo, tax =>
            {
                tax.Property(t => t.TaxNumber).HasComment("Vergi kimlik numarası (VKN - 10 hane) veya T.C. kimlik numarası (TCKN - 11 hane).");
                tax.Property(t => t.TaxOffice).HasComment("Vergi dairesi adı.");
                tax.Property(t => t.TaxOfficeCode).HasComment("GİB vergi dairesi kodu (system.tax_offices.Code referansı).");
            });
            entity.ComplexProperty(e => e.Contact, CommentContact);
            entity.ComplexProperty(e => e.Address, CommentAddress);
        });

        modelBuilder.CommentTable<CustomerEInvoiceAlias>(
            "Carinin GİB e-Fatura ve e-İrsaliye posta kutusu (PK) etiket tanımları."
        );
        modelBuilder.Entity<CustomerEInvoiceAlias>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Bağlı cari kimliği (customers.customers.Id).");
            entity.Property(e => e.DocumentKind).HasComment("Belge türü (1: E-Fatura / EInvoice, 2: E-İrsaliye / EDespatch).");
            entity.Property(e => e.Alias).HasComment("GİB posta kutusu (PK) veya gönderici birim etiketi (örn. urn:mail:defaultpk@...).");
            entity.Property(e => e.IsDefault).HasComment("Bu belge türü için varsayılan etiket olup olmadığı.");
        });

        modelBuilder.CommentTable<CustomerBankAccount>(
            "Cari hesaba ait banka ve IBAN bilgileri (tedarikçi ödemeleri ve mutabakat için)."
        );
        modelBuilder.Entity<CustomerBankAccount>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Bağlı cari kimliği (customers.customers.Id).");
            entity.Property(e => e.Iban).HasComment("Carinin IBAN numarası.");
            entity.Property(e => e.BankName).HasComment("Banka adı.");
            entity.Property(e => e.CurrencyType).HasComment("Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.SortOrder).HasComment("Arayüzdeki görüntüleme sırası.");
        });

        modelBuilder.CommentTable<CustomerDocument>(
            "Cariye eklenen sözleşme, fiyat listesi, vergi levhası, imza sirküleri vb. dosya üst verileri (dosya içeriği MinIO/S3'te saklanır)."
        );
        modelBuilder.Entity<CustomerDocument>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Bağlı cari kimliği (customers.customers.Id).");
            entity.Property(e => e.DocumentType).HasComment("Belge türü (0: Fiyat Listesi / PriceList, 1: Teklif / Quotation, 2: Sözleşme / Contract, 3: Vergi Levhası / TaxPlate, 4: İmza Sirküleri / SignatureCircular, 5: Diğer / Other).");
            entity.Property(e => e.Title).HasComment("Belge başlığı.");
            entity.Property(e => e.Description).HasComment("Belge hakkında kısa açıklama.");
            entity.Property(e => e.ObjectKey).HasComment("Dosyanın nesne depolamadaki (MinIO/S3) benzersiz anahtarı.");
            entity.Property(e => e.OriginalFileName).HasComment("Yüklenen dosyanın orijinal adı.");
            entity.Property(e => e.ContentType).HasComment("Dosyanın MIME içerik tipi.");
            entity.Property(e => e.SizeBytes).HasComment("Dosya boyutu (bayt).");
            entity.Property(e => e.ValidUntil).HasComment("Varsa belgenin geçerlilik bitiş tarihi (örn. sözleşme/yetki belgesi).");
        });

        modelBuilder.CommentTable<CustomerBranch>(
            "Cariye ait şube veya teslimat adresleri (irsaliye ve sevkiyat seçimi için)."
        );
        modelBuilder.Entity<CustomerBranch>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Bağlı cari kimliği (customers.customers.Id).");
            entity.Property(e => e.Name).HasComment("Şube veya teslimat noktası adı.");
            entity.ComplexProperty(e => e.Contact, CommentContact);
            entity.ComplexProperty(e => e.Address, CommentAddress);
        });

        modelBuilder.CommentTable<CustomerContact>(
            "Cari bünyesindeki yetkili/ilgili kişi kayıtları."
        );
        modelBuilder.Entity<CustomerContact>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Bağlı cari kimliği (customers.customers.Id).");
            entity.Property(e => e.Name).HasComment("İlgili kişinin adı.");
            entity.Property(e => e.Surname).HasComment("İlgili kişinin soyadı.");
            entity.Property(e => e.Title).HasComment("Görevi veya unvanı.");
            entity.Property(e => e.Gsm).HasComment("Cep telefonu numarası.");
            entity.Property(e => e.Email).HasComment("E-posta adresi.");
        });

        modelBuilder.CommentTable<CustomerNumber>(
            "Cariye ait sektörel veya özel sicil/abone numaraları (TAPDK, MERSİS, EPDK vb.)."
        );
        modelBuilder.Entity<CustomerNumber>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Bağlı cari kimliği (customers.customers.Id).");
            entity.Property(e => e.NumberType).HasComment("Numara türü (1: TAPDK, 2: MERSİS, 3: EPDK, 4: Müşteri No / CustomerNo).");
            entity.Property(e => e.Description).HasComment("İlgili numara değeri veya açıklaması.");
        });

        modelBuilder.CommentTable<CustomerNote>(
            "Cari kartına eklenen tarihçeli kullanıcı notları."
        );
        modelBuilder.Entity<CustomerNote>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Bağlı cari kimliği (customers.customers.Id).");
            entity.Property(e => e.Date).HasComment("Notun ilgili olduğu işlem/hatırlatma tarihi (UTC).");
            entity.Property(e => e.Note).HasComment("Not metni.");
        });

        modelBuilder.CommentTable<CustomerBalanceSnapshot>(
            "Finance modülündeki cari borç/alacak/bakiye toplamlarının Customers modülündeki eventual read-model kopyası."
        );
        modelBuilder.Entity<CustomerBalanceSnapshot>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Cari kimliği (customers.customers.Id; birincil anahtar).");
            entity.Property(e => e.DebitTotal).HasComment("Tüm para birimlerinin TRY karşılığı toplam borç tutarı.");
            entity.Property(e => e.CreditTotal).HasComment("Tüm para birimlerinin TRY karşılığı toplam alacak tutarı.");
            entity.Property(e => e.Balance).HasComment("Net TRY bakiye (Borç - Alacak; pozitif = cari bize borçlu).");
            entity.Property(e => e.CurrencyBalancesJson).HasComment("Para birimi bazlı borç/alacak/bakiye özeti (JSONB dizi).");
            entity.Property(e => e.Version).HasComment("Eski/tekrarlanan olayların yeni veriyi ezmesini önleyen sürüm damgası.");
        });
    }

    private static void CommentContact(ComplexPropertyBuilder<ContactInfo> contact)
    {
        contact.Property(c => c.Email).HasComment("İletişim e-posta adresi.");
        contact.Property(c => c.Phone).HasComment("Telefon numarası.");
        contact.Property(c => c.Fax).HasComment("Faks numarası.");
        contact.Property(c => c.Website).HasComment("Web sitesi adresi.");
    }

    private static void CommentAddress(ComplexPropertyBuilder<Address> address)
    {
        address.Property(a => a.CityId).HasComment("İl kimliği (system.cities.Id referansı; modüller arası gevşek bağlı).");
        address.Property(a => a.DistrictId).HasComment("İlçe kimliği (system.districts.Id referansı; modüller arası gevşek bağlı).");
        address.Property(a => a.Line).HasComment("Açık adres satırı.");
        address.Property(a => a.Neighborhood).HasComment("Mahalle adı.");
        address.Property(a => a.Street).HasComment("Cadde / sokak adı.");
        address.Property(a => a.BuildingNumber).HasComment("Bina / dış kapı numarası.");
        address.Property(a => a.DoorNumber).HasComment("Daire / iç kapı numarası.");
        address.Property(a => a.PostalCode).HasComment("5 haneli posta kodu.");
    }
}
