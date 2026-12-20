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
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Payload).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(e => e.OccurredOn)
                .HasFilter("\"ProcessedOn\" IS NULL AND \"FailedOn\" IS NULL");
            entity.HasIndex(e => e.ProcessedOn)
                .HasFilter("\"ProcessedOn\" IS NOT NULL");
        });
    }
}
