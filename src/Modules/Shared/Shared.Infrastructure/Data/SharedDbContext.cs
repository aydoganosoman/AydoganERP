using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Abstractions;
using Shared.Domain.Entities;

namespace Shared.Infrastructure.Data;

public class SharedDbContext : TenantDbContext, ISharedDbContext
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<TagGroup> TagGroups => Set<TagGroup>();
    public DbSet<Tag> Tags => Set<Tag>();

    public SharedDbContext(DbContextOptions<SharedDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("categories", "shared");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.TenantId).IsRequired();
            e.Property(x => x.CompanyId).IsRequired();
            // Deleting a group leaves its categories offered everywhere.
            e.HasOne<Group>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Group>(e =>
        {
            e.ToTable("groups", "shared");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.TenantId).IsRequired();
            e.Property(x => x.CompanyId).IsRequired();
        });

        modelBuilder.Entity<Folder>(e =>
        {
            e.ToTable("folders", "shared");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.TenantId).IsRequired();
            e.Property(x => x.CompanyId).IsRequired();
        });

        modelBuilder.Entity<TagGroup>(e =>
        {
            e.ToTable("tag_groups", "shared");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.TenantId).IsRequired();
            e.Property(x => x.CompanyId).IsRequired();
            e.HasMany(x => x.Tags)
             .WithOne()
             .HasForeignKey(t => t.TagGroupId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(e =>
        {
            e.ToTable("tags", "shared");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Color).HasMaxLength(7);
            e.Property(x => x.TenantId).IsRequired();
            e.Property(x => x.CompanyId).IsRequired();
        });

        modelBuilder.ApplySharedDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
