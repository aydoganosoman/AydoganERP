using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Infrastructure.Outbox;

public interface IOutboxDbContext
{
    DbSet<OutboxMessage> OutboxMessages { get; }
}

/// <summary>
/// Shared outbox store (backed by MasterDb) for cross-cutting infrastructure services
/// (such as deferred object-storage cleanup) that have no module DbContext of their own.
/// </summary>
public interface IDefaultOutboxDbContext : IOutboxDbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public static class OutboxModelBuilderExtensions
{
    public static void ConfigureOutbox(this ModelBuilder modelBuilder, string schema)
    {
        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.ToTable("outbox_messages", schema);
            entity.Metadata.SetComment(
                "Transactional Outbox mesaj kuyruğu; veritabanı işlemiyle atomik olarak kaydedilip RabbitMQ'ya yayınlanacak entegrasyon olaylarını tutar."
            );
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasComment("Outbox mesajının benzersiz kimliği (UUID).");
            entity.Property(e => e.EventType)
                .HasMaxLength(500)
                .IsRequired()
                .HasComment("Entegrasyon olayının tam .NET tip adı (AssemblyQualifiedName).");
            entity.Property(e => e.Payload)
                .HasColumnType("jsonb")
                .IsRequired()
                .HasComment("RabbitMQ'ya yayınlanacak serileştirilmiş olay verisi (JSONB).");
            entity.Property(e => e.OccurredOn).HasComment("Olayın üretildiği ve kuyruğa yazıldığı zaman (UTC).");
            entity.Property(e => e.ProcessedOn).HasComment("Olayın RabbitMQ'ya başarıyla yayınlandığı zaman (UTC); NULL ise henüz işlenmedi.");
            entity.Property(e => e.FailedOn).HasComment("Maksimum deneme sayısı aşıldığında kalıcı hata zamanı (UTC).");
            entity.Property(e => e.LockedUntil).HasComment("Çalışan arka plan işleyicinin mesaj üzerindeki geçici kilit bitiş zamanı (UTC).");
            entity.Property(e => e.RetryCount).HasComment("Başarısız yayınlama deneme sayısı.");
            entity.Property(e => e.Error).HasComment("Son başarısız denemenin hata mesajı veya istisna detayı.");
            entity.HasIndex(e => e.OccurredOn)
                .HasFilter("\"ProcessedOn\" IS NULL AND \"FailedOn\" IS NULL");
            entity.HasIndex(e => e.ProcessedOn)
                .HasFilter("\"ProcessedOn\" IS NOT NULL");
        });
    }
}
