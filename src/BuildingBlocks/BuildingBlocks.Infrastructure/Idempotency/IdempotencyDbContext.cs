using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Infrastructure.Idempotency;

public sealed class IdempotencyDbContext : DbContext
{
    public const string Schema = "idempotency";

    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    public IdempotencyDbContext(DbContextOptions<IdempotencyDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.ToTable("idempotency_records", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.ScopeKey).HasMaxLength(120).IsRequired();
            entity.Property(e => e.Method).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Path).HasMaxLength(300).IsRequired();
            entity.Property(e => e.IdempotencyKey).HasMaxLength(128).IsRequired();
            entity.Property(e => e.RequestHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.Status).HasConversion<short>().IsRequired();
            entity.Property(e => e.ResponseContentType).HasMaxLength(100);
            entity.Property(e => e.ResponseBody).HasColumnType("text");
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.LockExpiresAtUtc).IsRequired();
            entity.Property(e => e.ExpiresAtUtc).IsRequired();

            entity.HasIndex(e => new { e.ScopeKey, e.Method, e.Path, e.IdempotencyKey })
                .IsUnique();
            entity.HasIndex(e => e.ExpiresAtUtc);
        });

        modelBuilder.ApplyIdempotencyDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
