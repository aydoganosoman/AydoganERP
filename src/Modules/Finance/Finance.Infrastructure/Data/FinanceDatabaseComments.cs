using BuildingBlocks.Infrastructure.Data;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finance.Infrastructure.Data;

internal static class FinanceDatabaseComments
{
    public static void ApplyFinanceDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<SupplierProduct>(
            "Gelen e-faturalardaki tedarikçi ürün kodu/açıklaması ile ERP ürün kartı arasındaki öğrenilmiş eşleştirme tablosu."
        );
        modelBuilder.Entity<SupplierProduct>(entity =>
        {
            entity.Property(e => e.SupplierTaxNumber).HasComment("Tedarikçinin VKN veya TCKN numarası.");
            entity.Property(e => e.SupplierKey).HasComment("Tedarikçi faturasındaki ürün kodu/barkod/açıklamadan üretilen normalleştirilmiş eşleştirme anahtarı.");
            entity.Property(e => e.ProductId).HasComment("Eşleşen ERP ürün kimliği (inventory.products.Id referansı; modüller arası gevşek bağlı).");
        });

        modelBuilder.CommentTable<Invoice>(
            "Resmi satış ve alış faturaları (e-Fatura, e-Arşiv ve kağıt fatura) başlık tablosu; tutarlar, vergiler, ödeme durumu ve taraf anlık görüntüsünü tutar."
        );
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.Property(e => e.InvoiceType).HasComment("Fatura yönü (0: Satış-Giden / Outgoing, 1: Alış-Gelen / Incoming).");
            entity.Property(e => e.Kind).HasComment("Fatura türü (1: Satış / Sale, 2: İade / Return, 3: Tevkifat / Withholding, 4: İstisna / Exception, 5: Özel Matrah / SpecialBase, 6: İhraç Kayıtlı / ExportRegistered).");
            entity.Property(e => e.DocumentType).HasComment("Resmi e-belge türü (0: Kağıt-Belgesiz / None, 1: E-Fatura / EInvoice, 2: E-Arşiv / EArchive).");
            entity.Property(e => e.Scenario).HasComment("GİB fatura senaryosu (1: Temel / Basic, 2: Ticari / Commercial, 3: Yolcu Beraber / PassengerAccompanied, 4: İhracat / Export, 6: Kamu / Public, 7: E-Arşiv / EArchive).");
            entity.Property(e => e.Status).HasComment("Fatura yaşam döngüsü durumu (0: Taslak / Draft, 1: Kesildi-Onaylandı / Issued, 2: İptal Edildi / Cancelled).");
            entity.Property(e => e.PaymentStatus).HasComment("Ödeme durumu (0: Ödenmedi / Unpaid, 1: Kısmi Ödendi / PartiallyPaid, 2: Ödendi / Paid).");
            entity.Property(e => e.DocumentSeriesId).HasComment("Kullanılan belge serisi kimliği (company_settings.document_series.Id referansı).");
            entity.Property(e => e.DocumentNumber).HasComment("Belge numarası (gidenlerde seri + yıl + sıra; gelenlerde satıcının numarası).");
            entity.Property(e => e.Ettn).HasComment("Evrensel tekil tanımlama numarası (ETTN / UUID).");
            entity.Property(e => e.InvoiceDate).HasComment("Fatura düzenlenme tarihi.");
            entity.Property(e => e.IssueTime).HasComment("Fatura düzenlenme saati (Türkiye yerel saati).");
            entity.Property(e => e.DueDate).HasComment("Fatura vade tarihi.");
            entity.Property(e => e.PaymentDueDate).HasComment("Ödeme vade tarihi (e-belge XML PaymentTerms).");
            entity.Property(e => e.CustomerId).HasComment("İlgili cari kimliği (customers.customers.Id referansı; modüller arası gevşek bağlı).");
            entity.Property(e => e.CustomerName).HasComment("Liste sorguları için cari unvan anlık görüntüsü.");
            entity.Property(e => e.WarehouseId).HasComment("Stok hareketlerinde kullanılacak varsayılan depo kimliği (inventory.warehouses.Id referansı).");
            entity.Property(e => e.Currency).HasComment("Fatura para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.ExchangeRate).HasComment("TRY karşılığı döviz kuru (TRY faturalarda 1).");
            entity.Property(e => e.SubTotal).HasComment("İskonto öncesi ara toplam (brüt tutar).");
            entity.Property(e => e.DiscountTotal).HasComment("Satır ve dip toplam iskonto tutarı.");
            entity.Property(e => e.InvoiceDiscountRate).HasComment("Fatura altı (genel) iskonto oranı (%).");
            entity.Property(e => e.InvoiceDiscountAmount).HasComment("Fatura altı (genel) iskonto tutarı.");
            entity.Property(e => e.VatTotal).HasComment("Toplam hesaplanan KDV tutarı.");
            entity.Property(e => e.WithholdingTotal).HasComment("Toplam KDV tevkifat tutarı.");
            entity.Property(e => e.RoundingAmount).HasComment("Yuvarlama farkı tutarı.");
            entity.Property(e => e.Total).HasComment("Vergiler dahil genel fatura tutarı.");
            entity.Property(e => e.PayableTotal).HasComment("Tevkifat düşüldükten sonra ödenecek net tutar.");
            entity.Property(e => e.PaidAmount).HasComment("Tahsis edilmiş toplam ödeme/tahsilat tutarı.");
            entity.Property(e => e.ReplacesDespatch).HasComment("Faturanın irsaliye yerine geçip geçmediği.");
            entity.Property(e => e.ReturnInvoiceNumber).HasComment("İade faturasında referans verilen asıl fatura numarası.");
            entity.Property(e => e.ReturnInvoiceDate).HasComment("İade faturasında referans verilen asıl fatura tarihi.");
            entity.Property(e => e.OrderNumber).HasComment("İlişkili sipariş numarası.");
            entity.Property(e => e.OrderDate).HasComment("İlişkili sipariş tarihi.");
            entity.Property(e => e.PaymentMeansCode).HasComment("UN/ECE ödeme aracı kodu (örn. 30: Havale, 10: Nakit, 48: Kredi Kartı).");
            entity.Property(e => e.PaymentIban).HasComment("Faturada yazan ödeme IBAN numarası.");
            entity.Property(e => e.PaymentNote).HasComment("Ödeme açıklaması/koşulu.");
            entity.Property(e => e.IncotermsCode).HasComment("İhracat teslim şekli kodu (örn. EXW, FOB, CIF, DDP).");
            entity.Property(e => e.TransportModeCode).HasComment("Taşıma modu kodu (örn. 1: Deniz, 3: Kara, 4: Hava).");
            entity.Property(e => e.Notes).HasComment("Fatura notları.");
            entity.Property(e => e.CategoryId).HasComment("Belge kategori kimliği (shared.categories.Id referansı).");
            entity.Property(e => e.FolderId).HasComment("Belge klasör kimliği (shared.folders.Id referansı).");
            entity.Property(e => e.TagIds).HasComment("Belge etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");

            entity.OwnsOne(e => e.Party, CommentParty);
        });

        modelBuilder.CommentTable<InvoiceLine>(
            "Fatura satır kalemleri; ürün/hizmet, miktar, birim fiyat, iskonto, KDV, istisna, tevkifat ve GTİP bilgilerini içerir."
        );
        modelBuilder.Entity<InvoiceLine>(entity =>
        {
            entity.Property(e => e.InvoiceId).HasComment("Bağlı fatura kimliği (finance.invoices.Id).");
            entity.Property(e => e.LineNumber).HasComment("Fatura içindeki satır sırası.");
            entity.Property(e => e.ProductId).HasComment("Varsa bağlı ERP ürün kimliği (inventory.products.Id referansı).");
            entity.Property(e => e.ProductCode).HasComment("Satır anlık ürün kodu (SKU).");
            entity.Property(e => e.Barcode).HasComment("Satır anlık ürün barkodu.");
            entity.Property(e => e.Description).HasComment("Mal/hizmet açıklaması.");
            entity.Property(e => e.UnitCode).HasComment("Ölçü birimi kodu (system.unit_codes.Code).");
            entity.Property(e => e.WarehouseId).HasComment("Satır bazlı depo ezme (override) kimliği (inventory.warehouses.Id); NULL ise başlık deposu kullanılır.");
            entity.Property(e => e.Quantity).HasComment("Miktar.");
            entity.Property(e => e.UnitPrice).HasComment("Birim fiyat (KDV hariç).");
            entity.Property(e => e.GrossAmount).HasComment("İskonto öncesi brüt satır tutarı (Quantity * UnitPrice).");
            entity.Property(e => e.DiscountRate).HasComment("Efektif satır iskonto oranı (%).");
            entity.Property(e => e.DiscountAmount).HasComment("Toplam satır iskonto tutarı.");
            entity.Property(e => e.InvoiceDiscountShare).HasComment("Fatura altı genel iskontodan bu satıra düşen pay.");
            entity.Property(e => e.NetAmount).HasComment("İskontolar düşülmüş KDV matrahı.");
            entity.Property(e => e.VatRate).HasComment("Satır KDV oranı (%).");
            entity.Property(e => e.VatAmount).HasComment("Hesaplanan satır KDV tutarı.");
            entity.Property(e => e.VatExemptionCode).HasComment("GİB KDV istisna kodu (system.vat_exemption_codes.Code).");
            entity.Property(e => e.VatExemptionReason).HasComment("KDV istisna açıklaması.");
            entity.Property(e => e.WithholdingCode).HasComment("GİB KDV tevkifat kodu (system.withholding_codes.Code).");
            entity.Property(e => e.WithholdingRate).HasComment("Tevkifat oranı (%).");
            entity.Property(e => e.WithholdingAmount).HasComment("Hesaplanan KDV tevkifat tutarı.");
            entity.Property(e => e.LineTotal).HasComment("KDV dahil satır toplam tutarı.");
            entity.Property(e => e.CustomsCode).HasComment("İhracat satırları için GTİP kodu.");
            entity.Property(e => e.Note).HasComment("Satır açıklaması/notu.");
        });

        modelBuilder.CommentTable<Despatch>(
            "Giden sevk irsaliyeleri (e-İrsaliye); teslimat adresi, taşıyıcı/sürücü/araç bilgileri ve faturalandırma bağlantısını tutar."
        );
        modelBuilder.Entity<Despatch>(entity =>
        {
            entity.Property(e => e.Status).HasComment("İrsaliye durumu (0: Taslak / Draft, 1: Kesildi-Sevk Edildi / Issued).");
            entity.Property(e => e.DocumentNumber).HasComment("İrsaliye belge numarası.");
            entity.Property(e => e.Ettn).HasComment("E-İrsaliye evrensel tekil tanımlama numarası (ETTN).");
            entity.Property(e => e.DespatchDate).HasComment("İrsaliye düzenlenme tarihi.");
            entity.Property(e => e.ShipmentDate).HasComment("Fiili sevk tarihi.");
            entity.Property(e => e.CustomerId).HasComment("Alıcı cari kimliği (customers.customers.Id referansı).");
            entity.Property(e => e.CustomerName).HasComment("Liste sorguları için alıcı unvan anlık görüntüsü.");
            entity.Property(e => e.InvoiceId).HasComment("İrsaliye faturalaştırıldıysa bağlı fatura kimliği (finance.invoices.Id).");
            entity.Property(e => e.WarehouseId).HasComment("Çıkış yapılacak varsayılan depo kimliği (inventory.warehouses.Id referansı).");
            entity.Property(e => e.DeliveryBranchId).HasComment("Teslimat yapılan cari şube kimliği (customers.customer_branches.Id referansı).");
            entity.Property(e => e.DeliveryCity).HasComment("Teslimat ili.");
            entity.Property(e => e.DeliveryDistrict).HasComment("Teslimat ilçesi.");
            entity.Property(e => e.DeliveryAddressLine).HasComment("Teslimat açık adresi.");
            entity.Property(e => e.DeliveryPostalCode).HasComment("Teslimat posta kodu.");
            entity.Property(e => e.Notes).HasComment("İrsaliye notları.");
            entity.Property(e => e.CategoryId).HasComment("Belge kategori kimliği (shared.categories.Id referansı).");
            entity.Property(e => e.FolderId).HasComment("Belge klasör kimliği (shared.folders.Id referansı).");
            entity.Property(e => e.TagIds).HasComment("Belge etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");

            entity.OwnsOne(e => e.Party, CommentParty);
            entity.OwnsOne(e => e.Transport, transport =>
            {
                transport.Property(t => t.CarrierTaxNumber).HasComment("Taşıyıcı firma VKN/TCKN numarası.");
                transport.Property(t => t.CarrierName).HasComment("Taşıyıcı firma unvanı.");
                transport.Property(t => t.DriverName).HasComment("Sürücü adı.");
                transport.Property(t => t.DriverSurname).HasComment("Sürücü soyadı.");
                transport.Property(t => t.DriverIdNumber).HasComment("Sürücü T.C. kimlik numarası.");
                transport.Property(t => t.VehiclePlate).HasComment("Çekici / araç plaka numarası.");
                transport.Property(t => t.TrailerPlate).HasComment("Varsa dorse / römork plaka numarası.");
                transport.Property(t => t.CarrierCity).HasComment("Taşıyıcı firma ili.");
                transport.Property(t => t.CarrierDistrict).HasComment("Taşıyıcı firma ilçesi.");
            });
        });

        modelBuilder.CommentTable<DespatchLine>(
            "Sevk irsaliyesi ürün/miktar satırları."
        );
        modelBuilder.Entity<DespatchLine>(entity =>
        {
            entity.Property(e => e.DespatchId).HasComment("Bağlı irsaliye kimliği (finance.despatches.Id).");
            entity.Property(e => e.LineNumber).HasComment("İrsaliye içindeki satır sırası.");
            entity.Property(e => e.ProductId).HasComment("Bağlı ERP ürün kimliği (inventory.products.Id referansı).");
            entity.Property(e => e.ProductCode).HasComment("Ürün kodu (SKU) anlık görüntüsü.");
            entity.Property(e => e.Barcode).HasComment("Ürün barkodu anlık görüntüsü.");
            entity.Property(e => e.Description).HasComment("Sevk edilen mal açıklaması.");
            entity.Property(e => e.UnitCode).HasComment("Ölçü birimi kodu (system.unit_codes.Code).");
            entity.Property(e => e.WarehouseId).HasComment("Satır bazlı çıkış deposu ezmesi (inventory.warehouses.Id); NULL ise başlık deposu.");
            entity.Property(e => e.Quantity).HasComment("Sevk miktarı.");
            entity.Property(e => e.UnitPrice).HasComment("Opsiyonel bilgi amaçlı birim fiyat.");
        });

        modelBuilder.CommentTable<Driver>(
            "E-İrsaliye sevkiyatlarında hızlı seçim için tanımlı sürücü kartları."
        );
        modelBuilder.Entity<Driver>(entity =>
        {
            entity.Property(e => e.FirstName).HasComment("Sürücü adı.");
            entity.Property(e => e.LastName).HasComment("Sürücü soyadı.");
            entity.Property(e => e.IdNumber).HasComment("Sürücü T.C. kimlik numarası (şirket içinde benzersiz).");
            entity.Property(e => e.Phone).HasComment("Sürücü iletişim telefonu.");
            entity.Property(e => e.IsActive).HasComment("Sürücünün aktif/seçilebilir olup olmadığı.");
        });

        modelBuilder.CommentTable<Vehicle>(
            "E-İrsaliye sevkiyatlarında kullanılan araç ve dorse/römork plaka tanımları."
        );
        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.Property(e => e.PlateNumber).HasComment("Araç veya dorse plaka numarası (şirket içinde benzersiz).");
            entity.Property(e => e.Kind).HasComment("Araç türü (1: Araç/Çekici / Vehicle, 2: Dorse/Römork / Trailer).");
            entity.Property(e => e.IsActive).HasComment("Kaydın aktif/seçilebilir olup olmadığı.");
        });

        modelBuilder.CommentTable<CompanyBank>(
            "Şirketin çalıştığı ana banka kartları (şube, yetkili, kredi/POS limitleri); alt hesap, POS, kart ve çek/senet hesaplarını gruplar."
        );
        modelBuilder.Entity<CompanyBank>(entity =>
        {
            entity.Property(e => e.BankCode).HasComment("TCMB banka kodu (şirket içinde benzersiz; system.banks.Code referansı).");
            entity.Property(e => e.BankName).HasComment("Banka adı.");
            entity.Property(e => e.BranchName).HasComment("Çalışılan ana şube adı.");
            entity.Property(e => e.BranchCode).HasComment("Şube kodu.");
            entity.Property(e => e.OfficerName).HasComment("Banka müşteri temsilcisi / yetkili adı.");
            entity.Property(e => e.Phone).HasComment("Şube veya yetkili telefon numarası.");
            entity.Property(e => e.Email).HasComment("Şube veya yetkili e-posta adresi.");
            entity.Property(e => e.CreditLimit).HasComment("Banka genel kredi limiti.");
            entity.Property(e => e.PosLimit).HasComment("Banka genel POS işlem limiti.");
            entity.Property(e => e.Notes).HasComment("Banka kartı notları.");
            entity.Property(e => e.IsActive).HasComment("Banka kartının aktif olup olmadığı.");
        });

        modelBuilder.CommentTable<FinancialAccount>(
            "Şirketin nakit kasa, banka, POS, kredi kartı, yemek kartı ve çek/senet hesap tanımları ve anlık bakiyeleri."
        );
        modelBuilder.Entity<FinancialAccount>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Hesap adı (örn. Merkez TL Kasa, Garanti POS).");
            entity.Property(e => e.Code).HasComment("Opsiyonel şirket içi hesap kodu (şirket içinde benzersiz).");
            entity.Property(e => e.AccountType).HasComment("Hesap türü (0: Kasa / Cash, 1: Banka / Bank, 2: POS / Pos, 3: Kredi Kartı / CreditCard, 4: Yemek Kartı / MealCard, 5: Tahsil Çek/Senet / CheckCollection, 6: Teminat Çek/Senet / CheckCollateral).");
            entity.Property(e => e.Currency).HasComment("Hesap para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.OpeningBalance).HasComment("Hesap açılış bakiyesi.");
            entity.Property(e => e.CurrentBalance).HasComment("Hareketlerle güncellenen anlık hesap bakiyesi.");
            entity.Property(e => e.IsDefault).HasComment("Kendi şubesi, hesap türü ve para birimi için varsayılan hesap olup olmadığı.");
            entity.Property(e => e.BankProfileId).HasComment("Bağlı ana banka kartı kimliği (finance.company_banks.Id referansı).");
            entity.Property(e => e.CompanyBankAccountId).HasComment("İlişkili şirket banka IBAN kartı (company_settings.bank_accounts.Id referansı).");
            entity.Property(e => e.BankCode).HasComment("Banka/yemek kartı kodu (system.banks.Code referansı).");
            entity.Property(e => e.AcquirerId).HasComment("POS üye işyeri edinici (acquirer) kimliği.");
            entity.Property(e => e.TerminalSlotIndex).HasComment("Aynı banka altındaki fiziksel/sanal POS terminal sıra numarası.");
            entity.Property(e => e.SettlementAccountId).HasComment("POS/yemek kartı blokelerinin çözüleceği bağlı ana banka hesabı (finance.financial_accounts.Id).");
            entity.Property(e => e.CommissionRate).HasComment("Varsayılan POS/yemek kartı komisyon oranı (%).");
            entity.Property(e => e.SettlementDays).HasComment("POS/yemek kartı valör (bloke çözüm) süresi (gün).");
            entity.Property(e => e.Description).HasComment("Hesap açıklaması.");
            entity.Property(e => e.IsActive).HasComment("Hesabın aktif/işleme açık olup olmadığı.");
        });

        modelBuilder.CommentTable<CustomerLedgerEntry>(
            "Cari hesap ekstre/hareket defteri (resmi faturalar, gayriresmi ticari fişler, tahsilat, ödeme, çek/senet ve ters kayıtlar)."
        );
        modelBuilder.Entity<CustomerLedgerEntry>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Cari kimliği (customers.customers.Id referansı).");
            entity.Property(e => e.EntryDate).HasComment("Cari hareket tarihi (UTC).");
            entity.Property(e => e.Direction).HasComment("Hareket yönü (1: Borç / Debit, 2: Alacak / Credit).");
            entity.Property(e => e.SourceType).HasComment("Kaynak işlem türü (1: Açılış / OpeningBalance, 2: Fatura / Invoice, 3: Fatura İptal / InvoiceCancellation, 4: Tahsilat / Collection, 5: Ödeme / Payment, 6: Ters Kayıt / TransactionReversal, 7: Alınan Çek / CheckReceived, 8: Verilen Çek / CheckIssued, 9: Ciro / CheckEndorsed, 10: Karşılıksız / CheckBounced, 11: Çek İptal / CheckCancelled, 12: Satış Fişi / SalesReceipt, 13: Alış Fişi / PurchaseReceipt, 14: Satış İade Fişi / SalesReturnReceipt, 15: Alış İade Fişi / PurchaseReturnReceipt, 16: Fiş İptal / ReceiptCancellation, 17: Fiş Faturaya Dönüştü / ReceiptConvertedToInvoice).");
            entity.Property(e => e.SourceId).HasComment("Kaynak belge/işlem kimliği (çift kayıt önleme benzersizlik anahtarı).");
            entity.Property(e => e.ReversalOfId).HasComment("Ters kayıt ise iptal ettiği orijinal cari hareket kimliği (finance.customer_ledger_entries.Id).");
            entity.Property(e => e.IsOfficial).HasComment("Resmi belge hareketi olup olmadığı (true: fatura/resmi, false: faturasız ticari/perakende fiş).");
            entity.Property(e => e.Amount).HasComment("Hareket para birimindeki tutar.");
            entity.Property(e => e.Currency).HasComment("Hareket para birimi ISO 4217 kodu.");
            entity.Property(e => e.ExchangeRate).HasComment("TRY karşılığı döviz kuru.");
            entity.Property(e => e.TryAmount).HasComment("İşlem kurundan TRY karşılığı tutar.");
            entity.Property(e => e.DocumentNumber).HasComment("İlgili belge numarası.");
            entity.Property(e => e.Description).HasComment("Hareket açıklaması.");
        });

        modelBuilder.CommentTable<CustomerBalance>(
            "Cari x para birimi bazında anlık borç, alacak ve net bakiye özeti (eşzamanlılık için FOR UPDATE ile kilitlenir)."
        );
        modelBuilder.Entity<CustomerBalance>(entity =>
        {
            entity.Property(e => e.CustomerId).HasComment("Cari kimliği (customers.customers.Id referansı).");
            entity.Property(e => e.Currency).HasComment("Para birimi ISO 4217 kodu.");
            entity.Property(e => e.DebitTotal).HasComment("Toplam borç tutarı.");
            entity.Property(e => e.CreditTotal).HasComment("Toplam alacak tutarı.");
            entity.Property(e => e.Balance).HasComment("Net cari bakiye (DebitTotal - CreditTotal; pozitif ise cari bize borçlu).");
        });

        modelBuilder.CommentTable<FinancialTransaction>(
            "Kasa/banka/POS tahsilat, ödeme, virman, gelir/gider, çek tahsil/ödeme ve ters kayıt işlemleri başlık tablosu."
        );
        modelBuilder.Entity<FinancialTransaction>(entity =>
        {
            entity.Property(e => e.TransactionType).HasComment("İşlem türü (1: Tahsilat / Collection, 2: Ödeme / Payment, 3: Virman / Transfer, 4: Gelir / Income, 5: Gider / Expense, 6: Ters Kayıt / Reversal, 7: Çek-Senet Tahsili / CheckCollection, 8: Çek-Senet Ödemesi / CheckPayment).");
            entity.Property(e => e.PaymentChannel).HasComment("Ödeme kanalı (0: Nakit / Cash, 1: Havale-EFT / BankTransfer, 2: Kredi Kartı-POS / CreditCardPos, 3: Yemek Kartı / MealCard, 4: Çek / Check, 5: Senet / PromissoryNote).");
            entity.Property(e => e.TransactionDate).HasComment("İşlem tarihi (UTC).");
            entity.Property(e => e.AccountId).HasComment("Ana finansal hesap kimliği (finance.financial_accounts.Id).");
            entity.Property(e => e.CounterAccountId).HasComment("Virman işlemlerinde karşı finansal hesap kimliği (finance.financial_accounts.Id).");
            entity.Property(e => e.CustomerId).HasComment("Cari tahsilat/ödemesinde ilgili cari kimliği (customers.customers.Id referansı).");
            entity.Property(e => e.Amount).HasComment("Ana hesap para birimindeki işlem tutarı.");
            entity.Property(e => e.Currency).HasComment("Ana hesap para birimi ISO 4217 kodu.");
            entity.Property(e => e.ExchangeRate).HasComment("TRY karşılığı döviz kuru.");
            entity.Property(e => e.TryAmount).HasComment("TRY karşılığı tutar.");
            entity.Property(e => e.CounterAmount).HasComment("Dövizler arası virmanda karşı hesaba geçen tutar.");
            entity.Property(e => e.CounterCurrency).HasComment("Karşı hesap para birimi ISO 4217 kodu.");
            entity.Property(e => e.CounterExchangeRate).HasComment("Karşı hesap TRY kuru.");
            entity.Property(e => e.DocumentNumber).HasComment("Dekont/makbuz/işlem numarası.");
            entity.Property(e => e.Description).HasComment("İşlem açıklaması.");
            entity.Property(e => e.AcquirerId).HasComment("POS işlemlerinde edinici banka/kuruluş kimliği.");
            entity.Property(e => e.ApprovalCode).HasComment("POS banka provizyon/onay kodu.");
            entity.Property(e => e.ExternalReference).HasComment("Banka/cihaz/dış sistem referans numarası.");
            entity.Property(e => e.InstallmentCount).HasComment("Kredi kartı taksit sayısı.");
            entity.Property(e => e.IsReversed).HasComment("İşlemin ters kayıtla iptal edilip edilmediği.");
            entity.Property(e => e.ReversedAtUtc).HasComment("Ters kayıt oluşturulma zamanı (UTC).");
            entity.Property(e => e.ReversalTransactionId).HasComment("Bu işlemi iptal eden ters işlem kimliği.");
            entity.Property(e => e.ReversalOfTransactionId).HasComment("Ters işlem ise iptal ettiği orijinal işlem kimliği.");
            entity.Property(e => e.CategoryId).HasComment("Gelir/gider/işlem kategorisi (shared.categories.Id referansı).");
            entity.Property(e => e.FolderId).HasComment("Klasör kimliği (shared.folders.Id referansı).");
            entity.Property(e => e.TagIds).HasComment("Etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");
        });

        modelBuilder.CommentTable<AccountMovement>(
            "Finansal hesap (kasa/banka/POS) bazlı append-only giriş-çıkış hareket defteri ve işlem sonrası yürüyen bakiye."
        );
        modelBuilder.Entity<AccountMovement>(entity =>
        {
            entity.Property(e => e.AccountId).HasComment("Finansal hesap kimliği (finance.financial_accounts.Id).");
            entity.Property(e => e.TransactionId).HasComment("Bağlı finansal işlem kimliği (finance.financial_transactions.Id).");
            entity.Property(e => e.ReversalOfMovementId).HasComment("Ters hareket ise iptal ettiği orijinal hareket kimliği.");
            entity.Property(e => e.MovementDate).HasComment("Hareket tarihi (UTC).");
            entity.Property(e => e.Direction).HasComment("Hareket yönü (1: Giriş / In, 2: Çıkış / Out).");
            entity.Property(e => e.Amount).HasComment("Hesap para birimindeki hareket tutarı.");
            entity.Property(e => e.Currency).HasComment("Para birimi ISO 4217 kodu.");
            entity.Property(e => e.ExchangeRate).HasComment("TRY karşılığı döviz kuru.");
            entity.Property(e => e.TryAmount).HasComment("TRY karşılığı tutar.");
            entity.Property(e => e.BalanceAfter).HasComment("Bu hareket sonrası hesabın yürüyen bakiyesi.");
            entity.Property(e => e.DocumentNumber).HasComment("İlgili dekont/belge numarası.");
            entity.Property(e => e.Description).HasComment("Hareket açıklaması.");
        });

        modelBuilder.CommentTable<PaymentAllocation>(
            "Tahsilat ve ödeme işlemlerinin faturalarla eşleştirilmesi (fatura kapama / mahsup) tablosu."
        );
        modelBuilder.Entity<PaymentAllocation>(entity =>
        {
            entity.Property(e => e.TransactionId).HasComment("Bağlı tahsilat/ödeme işlemi kimliği (finance.financial_transactions.Id).");
            entity.Property(e => e.InvoiceId).HasComment("Kapatılan fatura kimliği (finance.invoices.Id).");
            entity.Property(e => e.AllocatedAmount).HasComment("Faturaya mahsup edilen tutar.");
            entity.Property(e => e.Currency).HasComment("Mahsup para birimi ISO 4217 kodu.");
            entity.Property(e => e.AllocatedAtUtc).HasComment("Eşleştirmenin yapıldığı zaman (UTC).");
        });

        modelBuilder.CommentTable<CheckNote>(
            "Alınan ve verilen çek/senet portföy kartları; vade, banka, keşideci ve güncel yaşam döngüsü durumunu tutar."
        );
        modelBuilder.Entity<CheckNote>(entity =>
        {
            entity.Property(e => e.Kind).HasComment("Evrak türü (1: Çek / Check, 2: Senet / PromissoryNote).");
            entity.Property(e => e.Direction).HasComment("Yön (1: Alınan-Müşteri / Received, 2: Verilen-Kendi / Issued).");
            entity.Property(e => e.Status).HasComment("Evrak durumu (1: Portföyde / InPortfolio, 2: Bankaya Tahsile Verildi / DepositedToBank, 3: Tahsil Edildi / Collected, 4: Ciro Edildi / Endorsed, 5: Ödendi / Paid, 6: Karşılıksız / Bounced, 7: İade Edildi / Returned, 8: İptal Edildi / Cancelled).");
            entity.Property(e => e.DocumentNumber).HasComment("Çek/senet üzerindeki seri/evrak numarası.");
            entity.Property(e => e.PortfolioNumber).HasComment("Şirket içi portföy takip numarası.");
            entity.Property(e => e.CustomerId).HasComment("Evrakın alındığı veya verildiği cari kimliği (customers.customers.Id referansı).");
            entity.Property(e => e.EndorsedToCustomerId).HasComment("Ciro edildiyse devredilen cari kimliği (customers.customers.Id referansı).");
            entity.Property(e => e.BankAccountId).HasComment("Tahsile/ödemeye bağlı şirket banka hesabı (finance.financial_accounts.Id).");
            entity.Property(e => e.SettlementTransactionId).HasComment("Tahsil veya ödeme anında oluşan finansal işlem kimliği (finance.financial_transactions.Id).");
            entity.Property(e => e.IssueDate).HasComment("Düzenlenme (keşide) tarihi.");
            entity.Property(e => e.DueDate).HasComment("Vade tarihi.");
            entity.Property(e => e.Amount).HasComment("Evrak tutarı.");
            entity.Property(e => e.Currency).HasComment("Para birimi ISO 4217 kodu.");
            entity.Property(e => e.ExchangeRate).HasComment("TRY karşılığı döviz kuru.");
            entity.Property(e => e.TryAmount).HasComment("TRY karşılığı tutar.");
            entity.Property(e => e.BankCode).HasComment("Çekin ait olduğu banka kodu (system.banks.Code).");
            entity.Property(e => e.BankName).HasComment("Banka adı.");
            entity.Property(e => e.BranchName).HasComment("Şube adı.");
            entity.Property(e => e.DrawerName).HasComment("Keşideci (borçlu) adı veya unvanı.");
            entity.Property(e => e.Notes).HasComment("Evrak notları.");
        });

        modelBuilder.CommentTable<CheckNoteHistory>(
            "Çek ve senetlerin tüm durum geçişlerinin (portföy, banka tahsil, ciro, karşılıksız, ödeme vb.) tarihçesi."
        );
        modelBuilder.Entity<CheckNoteHistory>(entity =>
        {
            entity.Property(e => e.CheckNoteId).HasComment("Bağlı çek/senet kimliği (finance.check_notes.Id).");
            entity.Property(e => e.FromStatus).HasComment("Önceki durum (1: Portföyde, 2: Bankada, 3: Tahsil Edildi, 4: Ciro Edildi, 5: Ödendi, 6: Karşılıksız, 7: İade, 8: İptal).");
            entity.Property(e => e.ToStatus).HasComment("Yeni durum (1: Portföyde, 2: Bankada, 3: Tahsil Edildi, 4: Ciro Edildi, 5: Ödendi, 6: Karşılıksız, 7: İade, 8: İptal).");
            entity.Property(e => e.EventDate).HasComment("Durum değişikliği tarihi (UTC).");
            entity.Property(e => e.CounterpartyCustomerId).HasComment("İşleme konu karşı cari kimliği (ciro/iade vb.).");
            entity.Property(e => e.AccountId).HasComment("İşleme konu finansal hesap kimliği (finance.financial_accounts.Id).");
            entity.Property(e => e.TransactionId).HasComment("Oluşan finansal işlem kimliği (finance.financial_transactions.Id).");
            entity.Property(e => e.Notes).HasComment("Geçiş notu/açıklaması.");
        });

        modelBuilder.CommentTable<CommercialReceipt>(
            "Resmi GİB faturası dışındaki alış/satış/iade ticari fişleri ve perakende hızlı satış (POS) fişleri başlık tablosu."
        );
        modelBuilder.Entity<CommercialReceipt>(entity =>
        {
            entity.Property(e => e.ReceiptNumber).HasComment("Otomatik numaralı fiş kodu (örn. SF-2026-000001, PSF-2026-000001).");
            entity.Property(e => e.ExternalDocumentNumber).HasComment("Harici YN ÖKC / el terminali / matbu fiş numarası.");
            entity.Property(e => e.ReceiptType).HasComment("Fiş türü (1: Satış / Sales, 2: Alış / Purchase, 3: Satış İade / SalesReturn, 4: Alış İade / PurchaseReturn).");
            entity.Property(e => e.Channel).HasComment("Satış kanalı (1: Ticari / Trade, 2: Perakende POS / RetailPos).");
            entity.Property(e => e.Status).HasComment("Fiş durumu (0: Taslak / Draft, 1: Kesinleştirildi / Posted, 2: İptal Edildi / Cancelled).");
            entity.Property(e => e.PriceMode).HasComment("Fiyat giriş modu (0: KDV Hariç / VatExcluded, 1: KDV Dahil / VatIncluded).");
            entity.Property(e => e.PaymentStatus).HasComment("Ödeme durumu (0: Ödenmedi / Unpaid, 1: Kısmi Ödendi / PartiallyPaid, 2: Ödendi / Paid).");
            entity.Property(e => e.ReceiptDate).HasComment("Fiş tarihi.");
            entity.Property(e => e.IssueTime).HasComment("Fiş düzenlenme saati (Türkiye yerel saati).");
            entity.Property(e => e.DueDate).HasComment("Vadeli fişlerde vade tarihi.");
            entity.Property(e => e.CustomerId).HasComment("İlgili cari kimliği (customers.customers.Id); perakende anonim satışta NULL olabilir.");
            entity.Property(e => e.CustomerName).HasComment("Cari adı anlık görüntüsü.");
            entity.Property(e => e.WarehouseId).HasComment("Stok çıkışı/girişi yapılacak varsayılan depo (inventory.warehouses.Id).");
            entity.Property(e => e.ReferenceReceiptId).HasComment("İade fişlerinde referans verilen asıl fiş kimliği (finance.commercial_receipts.Id).");
            entity.Property(e => e.Currency).HasComment("Para birimi ISO 4217 kodu.");
            entity.Property(e => e.ExchangeRate).HasComment("TRY karşılığı döviz kuru.");
            entity.Property(e => e.ReceiptDiscountRate).HasComment("Fiş altı genel iskonto oranı (%).");
            entity.Property(e => e.ReceiptDiscountAmount).HasComment("Fiş altı genel iskonto tutarı.");
            entity.Property(e => e.RoundingAmount).HasComment("Yuvarlama farkı tutarı.");
            entity.Property(e => e.SubTotal).HasComment("İskonto öncesi ara toplam.");
            entity.Property(e => e.DiscountTotal).HasComment("Toplam iskonto tutarı.");
            entity.Property(e => e.VatTotal).HasComment("Toplam KDV tutarı.");
            entity.Property(e => e.Total).HasComment("Genel toplam tutar.");
            entity.Property(e => e.PayableTotal).HasComment("Ödenecek net tutar.");
            entity.Property(e => e.PaidAmount).HasComment("Fişe bağlı toplam tahsilat/ödeme tutarı.");
            entity.Property(e => e.ConvertedInvoiceId).HasComment("Faturaya dönüştürüldüyse bağlı resmi fatura kimliği (finance.invoices.Id).");
            entity.Property(e => e.ConvertedAtUtc).HasComment("Faturaya dönüştürüldüğü zaman (UTC).");
            entity.Property(e => e.PostedAtUtc).HasComment("Fişin kesinleştirildiği zaman (UTC).");
            entity.Property(e => e.CancelledAtUtc).HasComment("Fişin iptal edildiği zaman (UTC).");
            entity.Property(e => e.CancellationReason).HasComment("İptal gerekçesi.");
            entity.Property(e => e.Notes).HasComment("Fiş notları.");
            entity.Property(e => e.CategoryId).HasComment("Kategori kimliği (shared.categories.Id referansı).");
            entity.Property(e => e.FolderId).HasComment("Klasör kimliği (shared.folders.Id referansı).");
            entity.Property(e => e.TagIds).HasComment("Etiket kimlikleri dizisi (shared.tags.Id referansları; GIN indeksli).");
        });

        modelBuilder.CommentTable<CommercialReceiptLine>(
            "Ticari ve perakende satış/alış fişi satır kalemleri."
        );
        modelBuilder.Entity<CommercialReceiptLine>(entity =>
        {
            entity.Property(e => e.ReceiptId).HasComment("Bağlı ticari fiş kimliği (finance.commercial_receipts.Id).");
            entity.Property(e => e.LineNumber).HasComment("Fiş içindeki satır sırası.");
            entity.Property(e => e.ProductId).HasComment("Bağlı ürün kimliği (inventory.products.Id referansı).");
            entity.Property(e => e.ProductCode).HasComment("Ürün kodu (SKU) anlık görüntüsü.");
            entity.Property(e => e.Barcode).HasComment("Ürün barkodu anlık görüntüsü.");
            entity.Property(e => e.Description).HasComment("Ürün/hizmet açıklaması.");
            entity.Property(e => e.UnitCode).HasComment("Ölçü birimi kodu (system.unit_codes.Code).");
            entity.Property(e => e.WarehouseId).HasComment("Satır bazlı depo ezmesi (inventory.warehouses.Id).");
            entity.Property(e => e.Quantity).HasComment("Miktar.");
            entity.Property(e => e.UnitPrice).HasComment("Girilen fiyat moduna göre birim fiyat.");
            entity.Property(e => e.GrossAmount).HasComment("İskonto öncesi brüt satır tutarı.");
            entity.Property(e => e.DiscountRate).HasComment("Efektif satır iskonto oranı (%).");
            entity.Property(e => e.DiscountAmount).HasComment("Satır iskonto tutarı.");
            entity.Property(e => e.ReceiptDiscountShare).HasComment("Fiş altı genel iskontodan bu satıra düşen pay.");
            entity.Property(e => e.NetAmount).HasComment("KDV hariç net matrah tutarı.");
            entity.Property(e => e.VatRate).HasComment("KDV oranı (%).");
            entity.Property(e => e.VatAmount).HasComment("Hesaplanan KDV tutarı.");
            entity.Property(e => e.LineTotal).HasComment("KDV dahil satır toplam tutarı.");
            entity.Property(e => e.Note).HasComment("Satır notu.");
        });

        modelBuilder.CommentTable<CommercialReceiptPayment>(
            "Ticari/perakende fişe ait parçalı veya tekli ödemeler (nakit alınan/para üstü, POS provizyon bilgileriyle)."
        );
        modelBuilder.Entity<CommercialReceiptPayment>(entity =>
        {
            entity.Property(e => e.ReceiptId).HasComment("Bağlı ticari fiş kimliği (finance.commercial_receipts.Id).");
            entity.Property(e => e.AccountId).HasComment("Ödemenin işlendiği finansal hesap kimliği (finance.financial_accounts.Id).");
            entity.Property(e => e.TransactionId).HasComment("Oluşan finansal işlem kimliği (finance.financial_transactions.Id).");
            entity.Property(e => e.PaymentChannel).HasComment("Ödeme kanalı (0: Nakit / Cash, 1: Havale-EFT / BankTransfer, 2: Kredi Kartı-POS / CreditCardPos, 3: Yemek Kartı / MealCard, 4: Çek / Check, 5: Senet / PromissoryNote).");
            entity.Property(e => e.Amount).HasComment("Fişe uygulanan net ödeme tutarı.");
            entity.Property(e => e.TenderedAmount).HasComment("Nakit ödemede müşterinin verdiği brüt tutar.");
            entity.Property(e => e.ChangeAmount).HasComment("Nakit ödemede müşteriye verilen para üstü.");
            entity.Property(e => e.Currency).HasComment("Para birimi ISO 4217 kodu.");
            entity.Property(e => e.ExchangeRate).HasComment("TRY karşılığı döviz kuru.");
            entity.Property(e => e.PaidAtUtc).HasComment("Ödeme zamanı (UTC).");
            entity.Property(e => e.AcquirerId).HasComment("POS edinici banka/kuruluş kimliği.");
            entity.Property(e => e.ApprovalCode).HasComment("POS onay/provizyon kodu.");
            entity.Property(e => e.ExternalReference).HasComment("Harici ödeme/cihaz referans numarası.");
            entity.Property(e => e.InstallmentCount).HasComment("Taksit sayısı.");
        });

        modelBuilder.CommentTable<CommercialReceiptSequence>(
            "Ticari ve perakende fiş türleri için yıl ve ön ek bazlı atomik sıra numarası sayaç tablosu."
        );
        modelBuilder.Entity<CommercialReceiptSequence>(entity =>
        {
            entity.Property(e => e.Prefix).HasComment("Fiş numara ön eki (örn. SF, AF, SIF, AIF, PSF, PIF).");
            entity.Property(e => e.Year).HasComment("Sayacın ait olduğu takvim yılı.");
            entity.Property(e => e.LastValue).HasComment("En son üretilen sıra numarası.");
        });
        modelBuilder.CommentTable<BranchSnapshot>(
            "TenantManagement şube kartlarının Finance modülündeki eventual read-model kopyası (sıralama/filtreleme için)."
        );
        modelBuilder.Entity<BranchSnapshot>(entity =>
        {
            entity.Property(e => e.Code).HasComment("Şube kodu (master.branches.Code kopyası).");
            entity.Property(e => e.Name).HasComment("Şube adı (master.branches.Name kopyası).");
            entity.Property(e => e.IsDefault).HasComment("Şirketin varsayılan şubesi olup olmadığı.");
            entity.Property(e => e.IsActive).HasComment("Şubenin aktif olup olmadığı.");
            entity.Property(e => e.Version).HasComment("Eski olayların yeni veriyi ezmesini önleyen sürüm numarası.");
        });
    }

    private static void CommentParty<TOwner>(OwnedNavigationBuilder<TOwner, InvoiceParty> party)
        where TOwner : class
    {
        party.Property(p => p.TaxNumber).HasComment("Belge anlık görüntüsündeki taraf VKN/TCKN numarası.");
        party.Property(p => p.Name).HasComment("Belge anlık görüntüsündeki taraf resmi unvanı.");
        party.Property(p => p.TaxOffice).HasComment("Belge anlık görüntüsündeki vergi dairesi adı.");
        party.Property(p => p.Country).HasComment("Belge anlık görüntüsündeki ülke adı.");
        party.Property(p => p.City).HasComment("Belge anlık görüntüsündeki il adı.");
        party.Property(p => p.District).HasComment("Belge anlık görüntüsündeki ilçe adı.");
        party.Property(p => p.AddressLine).HasComment("Belge anlık görüntüsündeki açık adres.");
        party.Property(p => p.Email).HasComment("Belge anlık görüntüsündeki e-posta adresi.");
        party.Property(p => p.Phone).HasComment("Belge anlık görüntüsündeki telefon numarası.");
        party.Property(p => p.PkAlias).HasComment("Belge gönderiminde kullanılan GİB posta kutusu (PK) etiketi.");
    }
}
