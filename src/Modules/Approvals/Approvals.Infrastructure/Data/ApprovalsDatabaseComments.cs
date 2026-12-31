using Approvals.Domain.Entities;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Infrastructure.Data;

internal static class ApprovalsDatabaseComments
{
    public static void ApplyApprovalsDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<ApprovalPolicy>(
            "Şirket bazlı belge onay politikaları; belge türü, tutar aralığı, para birimi ve şubeye göre çok adımlı onay rotalarını tanımlar."
        );
        modelBuilder.Entity<ApprovalPolicy>(entity =>
        {
            entity.Property(e => e.Name).HasComment("Onay politikasının tanımlayıcı adı.");
            entity.Property(e => e.DocumentType).HasComment("Onay gerektiren belge türü (0: Satış Teklifi, 1: Alış Teklifi, 2: Satış Siparişi, 3: Alış Siparişi, 4: Satış Faturası, 5: Alış Faturası, 6: İrsaliye, 7: Ödeme, 8: Stok Sayımı, 99: Özel).");
            entity.Property(e => e.MinAmount).HasComment("Politikanın geçerli olduğu alt tutar sınırı (NULL ise alt sınır yok).");
            entity.Property(e => e.MaxAmount).HasComment("Politikanın geçerli olduğu üst tutar sınırı (NULL ise üst sınır yok).");
            entity.Property(e => e.Currency).HasComment("Opsiyonel para birimi filtresi ISO 4217 kodu (NULL ise tüm para birimleri).");
            entity.Property(e => e.BranchId).HasComment("Opsiyonel şube filtresi (NULL ise şirketin tüm şubeleri için geçerlidir).");
            entity.Property(e => e.IsActive).HasComment("Politikanın aktif/kullanımda olup olmadığı.");
            entity.Property(e => e.Priority).HasComment("Eşleşme önceliği (yüksek değer önce değerlendirilir).");
        });

        modelBuilder.CommentTable<ApprovalPolicyStep>(
            "Bir onay politikasına bağlı sıralı onay adımları."
        );
        modelBuilder.Entity<ApprovalPolicyStep>(entity =>
        {
            entity.Property(e => e.PolicyId).HasComment("Bağlı onay politikası kimliği (approvals.approval_policies.Id).");
            entity.Property(e => e.StepOrder).HasComment("1 tabanlı onay adım sıra numarası.");
            entity.Property(e => e.Name).HasComment("Onay adımının açıklayıcı adı (örn. Şube Müdürü Onayı).");
            entity.Property(e => e.ApproverRoleName).HasComment("Bu adımı onaylamaya yetkili rol adı (opsiyonel).");
            entity.Property(e => e.ApproverUserId).HasComment("Bu adımı onaylamaya atanmış özel kullanıcı kimliği (opsiyonel).");
            entity.Property(e => e.RequireAll).HasComment("Adımdaki tüm onaylayıcıların onayının gerekip gerekmediği.");
        });

        modelBuilder.CommentTable<ApprovalRequest>(
            "Merkezi onay gelen kutusundaki belge onay talepleri; her belge için aynı anda en fazla bir bekleyen (Pending) talep bulunabilir."
        );
        modelBuilder.Entity<ApprovalRequest>(entity =>
        {
            entity.Property(e => e.PolicyId).HasComment("Eşleşen onay politikası kimliği (eşleşme yoksa varsayılan tek adımlı akış için NULL).");
            entity.Property(e => e.DocumentType).HasComment("Onaya gönderilen belge türü.");
            entity.Property(e => e.DocumentId).HasComment("Onaya gönderilen kaynak belgenin benzersiz kimliği.");
            entity.Property(e => e.DocumentNumber).HasComment("Kullanıcıya gösterilen kaynak belge numarası.");
            entity.Property(e => e.DocumentSummary).HasComment("Onay gelen kutusunda gösterilen kısa belge özeti.");
            entity.Property(e => e.Amount).HasComment("Onaya konu belge tutarı.");
            entity.Property(e => e.Currency).HasComment("Belge para birimi ISO 4217 kodu (örn. TRY).");
            entity.Property(e => e.RequestedByUserId).HasComment("Belgeyi onaya gönderen kullanıcı kimliği.");
            entity.Property(e => e.RequestedAtUtc).HasComment("Onay talebinin oluşturulma zamanı (UTC).");
            entity.Property(e => e.Status).HasComment("Talep durumu (0: Beklemede / Pending, 1: Onaylandı / Approved, 2: Reddedildi / Rejected, 3: İptal / Cancelled).");
            entity.Property(e => e.CurrentStepOrder).HasComment("Aktif bekleyen onay adım sıra numarası (1 tabanlı).");
            entity.Property(e => e.TotalSteps).HasComment("Talebin tamamlanması için gereken toplam onay adım sayısı.");
            entity.Property(e => e.CompletedAtUtc).HasComment("Talebin onay, red veya iptal ile sonuçlandığı zaman (UTC).");
            entity.Property(e => e.CompletedByUserId).HasComment("Talebi sonuçlandıran kullanıcı kimliği.");
            entity.Property(e => e.RejectionReason).HasComment("Red veya iptal gerekçesi.");
        });

        modelBuilder.CommentTable<ApprovalDecision>(
            "Onay talepleri üzerinde gerçekleştirilen gönderme, onaylama, red ve iptal aksiyonlarının değiştirilemez denetim günlüğü."
        );
        modelBuilder.Entity<ApprovalDecision>(entity =>
        {
            entity.Property(e => e.RequestId).HasComment("Bağlı onay talebi kimliği (approvals.approval_requests.Id).");
            entity.Property(e => e.StepOrder).HasComment("Kararın verildiği onay adım sıra numarası.");
            entity.Property(e => e.Action).HasComment("Aksiyon türü (0: Gönderildi / Submitted, 1: Onaylandı / Approved, 2: Reddedildi / Rejected, 3: İptal / Cancelled).");
            entity.Property(e => e.ActorUserId).HasComment("Aksiyonu gerçekleştiren kullanıcı kimliği.");
            entity.Property(e => e.Comment).HasComment("Karara ilişkin opsiyonel açıklama veya red gerekçesi.");
        });
    }
}
