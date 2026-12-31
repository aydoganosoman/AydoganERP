using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Orders.Domain.Entities;

namespace Orders.Infrastructure.Data;

internal static class OrdersDatabaseComments
{
    public static void ApplyOrdersDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<Quote>(
            "Alınan ve verilen teklif belgeleri; kayıtlı cari veya serbest müşteri/aday bilgisiyle oluşturulabilir ve onay sonrası siparişe dönüştürülür."
        );
        modelBuilder.Entity<Quote>(entity =>
        {
            entity.Property(e => e.DocumentNumber).HasComment("Şirket içinde benzersiz teklif belge numarası.");
            entity.Property(e => e.Direction).HasComment("Belge yönü (0: Satış / Verilen Teklif, 1: Alış / Alınan Teklif).");
            entity.Property(e => e.Status).HasComment("Teklif durumu (0: Taslak, 1: Onay Bekliyor, 2: Onaylandı, 3: Reddedildi, 4: Gönderildi, 5: Müşteri Kabul Etti, 6: Müşteri Reddetti, 7: Siparişe Dönüştürüldü, 8: Süresi Doldu, 9: İptal).");
            entity.Property(e => e.RevisionNo).HasComment("Teklif revizyon numarası (varsayılan 1).");
            entity.Property(e => e.QuoteDate).HasComment("Teklif düzenleme tarihi.");
            entity.Property(e => e.ValidUntil).HasComment("Teklifin geçerlilik bitiş tarihi (opsiyonel).");
            entity.Property(e => e.CustomerId).HasComment("Kayıtlı cari kimliği (serbest müşteri tekliflerinde NULL).");
            entity.Property(e => e.ProspectName).HasComment("Kayıtlı cari olmadığında girilen serbest müşteri/firma adı.");
            entity.Property(e => e.ProspectTaxNumber).HasComment("Serbest müşteri vergi veya T.C. kimlik numarası.");
            entity.Property(e => e.ProspectPhone).HasComment("Serbest müşteri iletişim telefonu.");
            entity.Property(e => e.ProspectEmail).HasComment("Serbest müşteri e-posta adresi.");
            entity.Property(e => e.ProspectAddress).HasComment("Serbest müşteri adresi.");
            entity.Property(e => e.Currency).HasComment("Belge para birimi ISO 4217 kodu (örn. TRY, USD, EUR).");
            entity.Property(e => e.ExchangeRate).HasComment("Belge tarihindeki döviz kuru.");
            entity.Property(e => e.Notes).HasComment("Teklife ilişkin genel açıklama veya şartlar.");
            entity.Property(e => e.SubTotal).HasComment("İskonto ve KDV hariç satır ara toplamı.");
            entity.Property(e => e.DiscountTotal).HasComment("Toplam iskonto tutarı.");
            entity.Property(e => e.VatTotal).HasComment("Toplam KDV tutarı.");
            entity.Property(e => e.GrandTotal).HasComment("İskonto düşülmüş, KDV dahil genel toplam.");
            entity.Property(e => e.ApprovalRequestId).HasComment("İlişkili merkezi onay talebi kimliği (approvals.approval_requests.Id).");
            entity.Property(e => e.ApprovedAtUtc).HasComment("Onaylandığı zaman (UTC).");
            entity.Property(e => e.ApprovedByUserId).HasComment("Onaylayan kullanıcı kimliği.");
            entity.Property(e => e.RejectionReason).HasComment("Onay red gerekçesi.");
            entity.Property(e => e.ConvertedOrderId).HasComment("Siparişe dönüştürüldüğünde oluşan sipariş kimliği.");
        });

        modelBuilder.CommentTable<QuoteLine>(
            "Teklif belgelerine ait ürün veya serbest kalem satırları."
        );
        modelBuilder.Entity<QuoteLine>(entity =>
        {
            entity.Property(e => e.QuoteId).HasComment("Bağlı teklif kimliği (orders.quotes.Id).");
            entity.Property(e => e.LineNumber).HasComment("1 tabanlı satır sıra numarası.");
            entity.Property(e => e.ProductId).HasComment("Envanter ürün kimliği (katalog dışı serbest kalemlerde NULL).");
            entity.Property(e => e.ProductCode).HasComment("Ürün veya stok kodu.");
            entity.Property(e => e.Description).HasComment("Satır ürün/hizmet açıklaması.");
            entity.Property(e => e.UnitCode).HasComment("Ölçü birimi kodu (varsayılan C62 - Adet).");
            entity.Property(e => e.Quantity).HasComment("Teklif edilen miktar.");
            entity.Property(e => e.UnitPrice).HasComment("KDV ve iskonto hariç birim fiyat.");
            entity.Property(e => e.DiscountRate).HasComment("Satır iskonto yüzdesi (0-100).");
            entity.Property(e => e.VatRate).HasComment("Satır KDV oranı yüzdesi (0-100).");
            entity.Property(e => e.LineSubTotal).HasComment("Miktar × birim fiyat ara toplamı.");
            entity.Property(e => e.LineDiscountAmount).HasComment("Satır iskonto tutarı.");
            entity.Property(e => e.LineVatAmount).HasComment("Satır KDV tutarı.");
            entity.Property(e => e.LineTotal).HasComment("İskonto düşülmüş, KDV dahil satır toplamı.");
        });

        modelBuilder.CommentTable<Order>(
            "Alınan ve verilen sipariş belgeleri; manuel giriş, teklif dönüşümü veya e-ticaret pazaryeri kanallarından oluşturulabilir."
        );
        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(e => e.DocumentNumber).HasComment("Şirket içinde benzersiz sipariş belge numarası.");
            entity.Property(e => e.Direction).HasComment("Sipariş yönü (0: Satış / Alınan Sipariş, 1: Alış / Verilen Sipariş).");
            entity.Property(e => e.Status).HasComment("Sipariş durumu (0: Taslak, 1: Onay Bekliyor, 2: Onaylandı, 3: Reddedildi, 4: Kısmen Karşılandı, 5: Tamamlandı, 6: İptal, 7: Kapatıldı).");
            entity.Property(e => e.OrderDate).HasComment("Sipariş düzenleme tarihi.");
            entity.Property(e => e.ExpectedDeliveryDate).HasComment("Tahmini teslim veya sevk tarihi.");
            entity.Property(e => e.SourceQuoteId).HasComment("Dönüştürüldüğü kaynak teklif kimliği (orders.quotes.Id).");
            entity.Property(e => e.CustomerId).HasComment("Kayıtlı cari kimliği (serbest müşteride NULL).");
            entity.Property(e => e.ProspectName).HasComment("Kayıtlı cari olmadığında girilen serbest müşteri adı.");
            entity.Property(e => e.ProspectTaxNumber).HasComment("Serbest müşteri vergi veya T.C. kimlik numarası.");
            entity.Property(e => e.ProspectPhone).HasComment("Serbest müşteri iletişim telefonu.");
            entity.Property(e => e.ProspectEmail).HasComment("Serbest müşteri e-posta adresi.");
            entity.Property(e => e.ProspectAddress).HasComment("Serbest müşteri adresi.");
            entity.Property(e => e.Currency).HasComment("Sipariş para birimi ISO 4217 kodu.");
            entity.Property(e => e.ExchangeRate).HasComment("Sipariş tarihindeki döviz kuru.");
            entity.Property(e => e.WarehouseId).HasComment("Sevk veya mal kabul yapılacak varsayılan depo kimliği.");
            entity.Property(e => e.ReserveStockOnApproval).HasComment("Onaylandığında otomatik stok rezervasyonu yapılıp yapılmayacağı.");
            entity.Property(e => e.IsStockReserved).HasComment("Sipariş için aktif stok rezervasyonu bulunup bulunmadığı.");
            entity.Property(e => e.SourceChannel).HasComment("Kaynak kanal (0: Manuel, 1: Teklif Dönüşümü, 2: Trendyol, 3: Hepsiburada, 4: Shopify, 5: WooCommerce, 6: N11, 7: API).");
            entity.Property(e => e.ExternalOrderId).HasComment("Harici kanal/pazaryeri sipariş benzersiz kimliği.");
            entity.Property(e => e.ExternalOrderNumber).HasComment("Harici kanal/pazaryeri sipariş numarası.");
            entity.Property(e => e.IntegrationConnectionId).HasComment("Harici entegrasyon bağlantı tanımı kimliği.");
            entity.Property(e => e.CargoCompany).HasComment("Taşıyıcı kargo firması adı.");
            entity.Property(e => e.CargoTrackingNumber).HasComment("Kargo takip numarası.");
            entity.Property(e => e.ShippingAddress).HasComment("Teslimat adresi.");
            entity.Property(e => e.Notes).HasComment("Siparişe ilişkin genel notlar.");
            entity.Property(e => e.SubTotal).HasComment("İskonto ve KDV hariç satır ara toplamı.");
            entity.Property(e => e.DiscountTotal).HasComment("Toplam iskonto tutarı.");
            entity.Property(e => e.VatTotal).HasComment("Toplam KDV tutarı.");
            entity.Property(e => e.GrandTotal).HasComment("İskonto düşülmüş, KDV dahil genel toplam.");
            entity.Property(e => e.ApprovalRequestId).HasComment("İlişkili merkezi onay talebi kimliği (approvals.approval_requests.Id).");
            entity.Property(e => e.ApprovedAtUtc).HasComment("Onaylandığı zaman (UTC).");
            entity.Property(e => e.ApprovedByUserId).HasComment("Onaylayan kullanıcı kimliği.");
            entity.Property(e => e.RejectionReason).HasComment("Onay red gerekçesi.");
        });

        modelBuilder.CommentTable<OrderLine>(
            "Sipariş belgelerine ait satırlar; sevk edilen ve faturalanan miktarları izler."
        );
        modelBuilder.Entity<OrderLine>(entity =>
        {
            entity.Property(e => e.OrderId).HasComment("Bağlı sipariş kimliği (orders.orders.Id).");
            entity.Property(e => e.LineNumber).HasComment("1 tabanlı satır sıra numarası.");
            entity.Property(e => e.ProductId).HasComment("Envanter ürün kimliği (katalog dışı serbest kalemlerde NULL).");
            entity.Property(e => e.ProductCode).HasComment("Ürün veya stok kodu.");
            entity.Property(e => e.Description).HasComment("Satır ürün/hizmet açıklaması.");
            entity.Property(e => e.UnitCode).HasComment("Ölçü birimi kodu (varsayılan C62 - Adet).");
            entity.Property(e => e.Quantity).HasComment("Sipariş edilen miktar.");
            entity.Property(e => e.UnitPrice).HasComment("KDV ve iskonto hariç birim fiyat.");
            entity.Property(e => e.DiscountRate).HasComment("Satır iskonto yüzdesi (0-100).");
            entity.Property(e => e.VatRate).HasComment("Satır KDV oranı yüzdesi (0-100).");
            entity.Property(e => e.LineSubTotal).HasComment("Miktar × birim fiyat ara toplamı.");
            entity.Property(e => e.LineDiscountAmount).HasComment("Satır iskonto tutarı.");
            entity.Property(e => e.LineVatAmount).HasComment("Satır KDV tutarı.");
            entity.Property(e => e.LineTotal).HasComment("İskonto düşülmüş, KDV dahil satır toplamı.");
            entity.Property(e => e.DespatchedQuantity).HasComment("İrsaliye ile sevk edilmiş toplam miktar.");
            entity.Property(e => e.InvoicedQuantity).HasComment("Faturaya aktarılmış toplam miktar.");
        });

        modelBuilder.CommentTable<OrderDocumentLink>(
            "Sipariş satırları ile oluşturulan irsaliye ve fatura belgeleri arasındaki izlenebilirlik bağlantıları."
        );
        modelBuilder.Entity<OrderDocumentLink>(entity =>
        {
            entity.Property(e => e.OrderId).HasComment("Bağlı sipariş kimliği (orders.orders.Id).");
            entity.Property(e => e.OrderNumber).HasComment("Sipariş belge numarası (denormalize).");
            entity.Property(e => e.OrderDate).HasComment("Sipariş belge tarihi (denormalize).");
            entity.Property(e => e.OrderLineId).HasComment("Bağlı sipariş satır kimliği (orders.order_lines.Id).");
            entity.Property(e => e.TargetDocumentType).HasComment("Hedef belge türü (0: İrsaliye, 1: Fatura).");
            entity.Property(e => e.TargetDocumentId).HasComment("Hedef irsaliye veya fatura belge kimliği.");
            entity.Property(e => e.TargetDocumentNumber).HasComment("Hedef belge numarası (opsiyonel).");
            entity.Property(e => e.Quantity).HasComment("Hedef belgeye aktarılan miktar.");
        });
    }
}
