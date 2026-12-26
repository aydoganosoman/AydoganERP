using BuildingBlocks.Infrastructure.Data;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Infrastructure.Data;

internal static class EInvoiceDatabaseComments
{
    public static void ApplyEInvoiceDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<EInvoiceSubmission>(
            "Giden e-Fatura, e-Arşiv ve e-İrsaliye belgelerinin özel entegratöre gönderim kuyruğu, durum takibi ve yeniden deneme kayıtları."
        );
        modelBuilder.Entity<EInvoiceSubmission>(entity =>
        {
            entity.Property(e => e.InvoiceId).HasComment("Kaynak belge kimliği (finance.invoices.Id veya e-irsaliye için finance.despatches.Id; modüller arası gevşek bağlı).");
            entity.Property(e => e.DocumentKind).HasComment("Giden belge türü (1: E-Fatura / EInvoice, 2: E-Arşiv / EArchive, 3: E-İrsaliye / EDespatch).");
            entity.Property(e => e.DocumentNumber).HasComment("GİB seri numaralı belge numarası (örn. ABC2026000000001).");
            entity.Property(e => e.Ettn).HasComment("Belgenin evrensel tekil tanımlama numarası (ETTN / UUID).");
            entity.Property(e => e.ProviderKey).HasComment("Kullanılan özel entegratör kodu (örn. MySoft, Bien, AydoganGateway).");
            entity.Property(e => e.Status).HasComment("Gönderim yaşam döngüsü durumu (1: Kuyrukta / Queued, 2: İşleniyor / Processing, 3: İletildi / Delivered, 4: Kabul Edildi / Accepted, 5: Reddedildi / Rejected, 6: Hatalı / Failed, 7: İptal Edildi / Cancelled).");
            entity.Property(e => e.ProviderStatus).HasComment("Entegratörden/GİB'den dönen ham durum kodu veya mesajı.");
            entity.Property(e => e.ProviderReference).HasComment("Entegratör tarafındaki tekil belge/işlem referans numarası.");
            entity.Property(e => e.Detail).HasComment("Hata, red veya işlem detay açıklaması.");
            entity.Property(e => e.AwaitsBuyerAnswer).HasComment("Ticari e-faturada alıcıdan kabul/red yanıtı beklenip beklenmediği.");
            entity.Property(e => e.QueuedAt).HasComment("Gönderimin kuyruğa alındığı zaman (UTC).");
            entity.Property(e => e.SentAt).HasComment("Belgenin entegratöre başarıyla gönderildiği zaman (UTC).");
            entity.Property(e => e.LastCheckedAt).HasComment("Entegratörden en son durum sorgusu yapılan zaman (UTC).");
            entity.Property(e => e.SendAttempts).HasComment("Toplam gönderim deneme sayısı.");
            entity.Property(e => e.StatusChecks).HasComment("Toplam durum sorgulama sayısı.");
            entity.Property(e => e.NextAttemptAt).HasComment("Bir sonraki otomatik gönderim/sorgu deneme zamanı (UTC).");
            entity.Property(e => e.LeasedUntil).HasComment("Arka plan işleyicinin kayıt üzerindeki geçici kilit bitiş zamanı (UTC).");
        });

        modelBuilder.CommentTable<IncomingInvoice>(
            "Entegratörden senkronize edilen gelen e-Faturalar (alış faturaları), ticari kabul/red yanıt durumları ve ERP alış faturası eşleşmeleri."
        );
        modelBuilder.Entity<IncomingInvoice>(entity =>
        {
            entity.Property(e => e.ProviderKey).HasComment("Belgeyi getiren özel entegratör kodu.");
            entity.Property(e => e.Ettn).HasComment("Gelen faturanın evrensel tekil tanımlama numarası (ETTN).");
            entity.Property(e => e.DocumentNumber).HasComment("Satıcının kestiği GİB fatura numarası.");
            entity.Property(e => e.Profile).HasComment("GİB fatura senaryosu (örn. TEMELFATURA, TICARIFATURA).");
            entity.Property(e => e.InvoiceTypeCode).HasComment("GİB fatura tipi kodu (örn. SATIS, IADE, TEVKIFAT, ISTISNA).");
            entity.Property(e => e.IssueDate).HasComment("Fatura düzenlenme tarihi.");
            entity.Property(e => e.ReceivedAt).HasComment("Belgenin GİB/entegratör gelen kutusuna düştüğü zaman (UTC).");
            entity.Property(e => e.SenderTaxNumber).HasComment("Gönderici (tedarikçi) VKN veya TCKN numarası.");
            entity.Property(e => e.SenderName).HasComment("Gönderici (tedarikçi) resmi unvanı.");
            entity.Property(e => e.Currency).HasComment("Fatura para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.ExchangeRate).HasComment("Fatura döviz kuru.");
            entity.Property(e => e.TaxExclusiveAmount).HasComment("KDV hariç (matrah) toplam tutar.");
            entity.Property(e => e.TaxTotal).HasComment("Toplam vergi/KDV tutarı.");
            entity.Property(e => e.PayableAmount).HasComment("Ödenecek genel toplam tutar.");
            entity.Property(e => e.Status).HasComment("Gelen fatura durumu (1: Alındı / Received, 2: Yanıt Bekliyor / AwaitingAnswer, 3: Kabul Edildi / Accepted, 4: Reddedildi / Rejected, 5: İptal Edildi / Cancelled).");
            entity.Property(e => e.ProviderStatus).HasComment("Entegratörden gelen ham durum bilgisi.");
            entity.Property(e => e.Detail).HasComment("Durum veya hata detay açıklaması.");
            entity.Property(e => e.AnswerReason).HasComment("Ticari fatura red/kabul yanıtında girilen gerekçe.");
            entity.Property(e => e.AnsweredAt).HasComment("Kabul veya red yanıtının gönderildiği zaman (UTC).");
            entity.Property(e => e.PurchaseInvoiceId).HasComment("ERP'de alış faturası olarak içeri alındıysa bağlı fatura kimliği (finance.invoices.Id referansı).");
            entity.Property(e => e.FirstSeenAt).HasComment("Kaydın sistem tarafından ilk görüldüğü zaman (UTC).");
            entity.Property(e => e.LastSyncedAt).HasComment("Entegratörle en son güncellendiği zaman (UTC).");
        });

        modelBuilder.CommentTable<IncomingDespatch>(
            "Entegratörden senkronize edilen gelen e-İrsaliyeler, irsaliye yanıtı (kabul/red/eksik) ve depo mal kabul fişi eşleşmeleri."
        );
        modelBuilder.Entity<IncomingDespatch>(entity =>
        {
            entity.Property(e => e.ProviderKey).HasComment("Belgeyi getiren özel entegratör kodu.");
            entity.Property(e => e.Ettn).HasComment("Gelen irsaliyenin evrensel tekil tanımlama numarası (ETTN).");
            entity.Property(e => e.DocumentNumber).HasComment("Göndericinin kestiği e-İrsaliye numarası.");
            entity.Property(e => e.IssueDate).HasComment("İrsaliye düzenlenme tarihi.");
            entity.Property(e => e.ReceivedAt).HasComment("İrsaliyenin gelen kutusuna düştüğü zaman (UTC).");
            entity.Property(e => e.SenderTaxNumber).HasComment("Gönderici VKN veya TCKN numarası.");
            entity.Property(e => e.SenderName).HasComment("Gönderici resmi unvanı.");
            entity.Property(e => e.Status).HasComment("Gelen irsaliye durumu (1: Yanıt Bekliyor / AwaitingReceipt, 2: Yanıtlandı / Answered, 3: İptal Edildi / Cancelled).");
            entity.Property(e => e.ProviderStatus).HasComment("Entegratörden gelen ham durum bilgisi.");
            entity.Property(e => e.DeliveredAt).HasComment("Fiili teslim/teslim alma zamanı (UTC).");
            entity.Property(e => e.ReceiptNote).HasComment("İrsaliye yanıtında (ReceiptAdvice) girilen mal kabul notu.");
            entity.Property(e => e.ReceiptReference).HasComment("İrsaliye yanıtı belge numarası/referansı.");
            entity.Property(e => e.AnsweredAt).HasComment("İrsaliye yanıtının gönderildiği zaman (UTC).");
            entity.Property(e => e.StockVoucherId).HasComment("Mal kabul yapıldıysa oluşan stok giriş fişi kimliği (inventory.stock_vouchers.Id referansı).");
            entity.Property(e => e.FirstSeenAt).HasComment("Kaydın sistem tarafından ilk görüldüğü zaman (UTC).");
            entity.Property(e => e.LastSyncedAt).HasComment("Entegratörle en son güncellendiği zaman (UTC).");
        });

        modelBuilder.CommentTable<DespatchAnswerRecord>(
            "Giden e-İrsaliyelere alıcılar tarafından gönderilen irsaliye yanıtları (ReceiptAdvice — teslim alınan/reddedilen/eksik kalemler)."
        );
        modelBuilder.Entity<DespatchAnswerRecord>(entity =>
        {
            entity.Property(e => e.DespatchId).HasComment("İlişkili giden irsaliye kimliği (finance.despatches.Id referansı; modüller arası gevşek bağlı).");
            entity.Property(e => e.Ettn).HasComment("Alıcının gönderdiği irsaliye yanıtının ETTN numarası.");
            entity.Property(e => e.Number).HasComment("İrsaliye yanıt belgesi numarası.");
            entity.Property(e => e.IssuedAt).HasComment("Yanıt belgesinin düzenlenme zamanı (UTC).");
            entity.Property(e => e.DeliveredAt).HasComment("Alıcının beyan ettiği teslim zamanı (UTC).");
            entity.Property(e => e.Note).HasComment("Alıcının genel kabul/eksik/red notu.");
            entity.Property(e => e.FetchedAt).HasComment("Yanıtın entegratörden çekildiği zaman (UTC).");
        });

        modelBuilder.CommentTable<InboxSync>(
            "Şirket başına bir adet tutulan gelen kutusu (e-Fatura ve e-İrsaliye) arka plan senkronizasyon imleci ve hata durumu."
        );
        modelBuilder.Entity<InboxSync>(entity =>
        {
            entity.Property(e => e.ProviderKey).HasComment("Senkronize edilen özel entegratör kodu.");
            entity.Property(e => e.SyncedUntil).HasComment("Gelen e-Faturaların en son tarandığı tarih/saat sınırı (UTC).");
            entity.Property(e => e.DespatchesSyncedUntil).HasComment("Gelen e-İrsaliyelerin en son tarandığı tarih/saat sınırı (UTC).");
            entity.Property(e => e.LastSyncedAt).HasComment("Son başarılı senkronizasyon zamanı (UTC).");
            entity.Property(e => e.NextSyncAt).HasComment("Bir sonraki planlanan senkronizasyon zamanı (UTC).");
            entity.Property(e => e.LeasedUntil).HasComment("Arka plan işleyicinin geçici kilit bitiş zamanı (UTC).");
            entity.Property(e => e.Failures).HasComment("Ardışık başarısız senkronizasyon sayısı (geri çekilme / backoff için).");
            entity.Property(e => e.LastError).HasComment("Son e-Fatura senkronizasyon hatası.");
            entity.Property(e => e.DespatchError).HasComment("Son e-İrsaliye senkronizasyon hatası.");
        });
    }
}
