using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace BuildingBlocks.Infrastructure.Inbox;

public interface IInboxDbContext
{
    DbSet<InboxMessage> InboxMessages { get; }
    DatabaseFacade Database { get; }
    Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker ChangeTracker { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Shared inbox store (backed by MasterDb) for consumers that have no module DbContext of their own
/// (such as object-storage cleanup).
/// </summary>
public interface IDefaultInboxDbContext : IInboxDbContext
{
}

public static class InboxModelBuilderExtensions
{
    public static void ConfigureInbox(this ModelBuilder modelBuilder, string schema, bool excludeFromMigrations = false)
    {
        modelBuilder.Entity<InboxMessage>(entity =>
        {
            entity.ToTable("inbox_messages", schema, table =>
            {
                if (excludeFromMigrations)
                {
                    table.ExcludeFromMigrations();
                }
            });

            entity.HasKey(e => new { e.MessageId, e.Consumer });
            entity.Property(e => e.Consumer).HasMaxLength(250).IsRequired();
            entity.Property(e => e.ProcessedOn).IsRequired();
            entity.HasIndex(e => e.ProcessedOn);
        });
    }
}
