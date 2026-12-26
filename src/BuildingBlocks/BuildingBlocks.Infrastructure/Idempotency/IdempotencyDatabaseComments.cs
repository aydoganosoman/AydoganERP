using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Infrastructure.Idempotency;

internal static class IdempotencyDatabaseComments
{
    public static void ApplyIdempotencyDatabaseComments(this ModelBuilder modelBuilder)
    {
        modelBuilder.CommentTable<IdempotencyRecord>(
            "HTTP Idempotency-Key kayıtları; kritik POST/PATCH isteklerinin ağ tekrarında veya çift tıklamada ikinci kez çalıştırılmasını önleyip ilk yanıtı yeniden döndürür."
        );

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.Property(e => e.ScopeKey).HasComment("Kiracı/şirket ve kullanıcı bağlamını ayıran kapsam anahtarı.");
            entity.Property(e => e.Method).HasComment("HTTP metodu (örn. POST, PATCH).");
            entity.Property(e => e.Path).HasComment("İstek yapılan API uç noktası yolu.");
            entity.Property(e => e.IdempotencyKey).HasComment("İstemcinin gönderdiği benzersiz Idempotency-Key başlık değeri (genellikle UUID v4).");
            entity.Property(e => e.RequestHash).HasComment("İstek gövdesinin SHA-256 özeti; aynı anahtarla farklı gövde gönderilmesini tespit etmek için kullanılır.");
            entity.Property(e => e.Status).HasComment("İstek işlenme durumu (0: İşleniyor / InProgress, 1: Tamamlandı / Completed).");
            entity.Property(e => e.ResponseStatusCode).HasComment("Kaydedilen HTTP yanıt durum kodu (örn. 200, 201, 400).");
            entity.Property(e => e.ResponseContentType).HasComment("Kaydedilen HTTP yanıtının Content-Type başlığı.");
            entity.Property(e => e.ResponseBody).HasComment("Tekrar eden isteklerde aynı sonucu döndürmek için saklanan HTTP yanıt gövdesi.");
            entity.Property(e => e.LockExpiresAtUtc).HasComment("İşleniyor (InProgress) durumundaki kaydın kilidinin düşeceği zaman (UTC).");
            entity.Property(e => e.ExpiresAtUtc).HasComment("Kaydın temizleme servisi tarafından silinebileceği son geçerlilik zamanı (UTC).");
        });
    }
}
