using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using Identity.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Data;

public class IdentityDbContext : DbContext, IIdentityDbContext, IInboxDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<TenantUser> TenantUsers => Set<TenantUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<UserLoginHistory> UserLoginHistories => Set<UserLoginHistory>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public IdentityDbContext(DbContextOptions<IdentityDbContext> options)
        : base(options)
    {
    }

    public async Task RunExclusiveAsync(Guid tenantId, Func<Task> work, CancellationToken cancellationToken)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({tenantId.ToString()}, 0))", cancellationToken);

        await work();

        await transaction.CommitAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        const string schema = "master";

        // master.inbox_messages is owned and migrated by TenantManagement; Identity only maps it.
        modelBuilder.ConfigureInbox(schema, excludeFromMigrations: true);

        // master.tenants is owned and migrated by TenantManagement; Identity only maps it.
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.ToTable("tenants", schema, t => t.ExcludeFromMigrations());
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Subdomain).HasMaxLength(100).IsRequired();
            entity.Property(e => e.CustomDomain).HasMaxLength(150);
            entity.Property(e => e.IsActive).IsRequired();

            entity.HasIndex(e => e.Subdomain).IsUnique();
        });

        // Map User
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).HasMaxLength(150).IsRequired();
            entity.Property(e => e.PasswordHash).IsRequired();
            entity.Property(e => e.IsGlobalSuperAdmin).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.LastLoginIp).HasMaxLength(64);
            entity.Property(e => e.LastLoginDevice).HasMaxLength(200);
            entity.Property(e => e.LastLoginUserAgent).HasMaxLength(512);

            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Map TenantUser (Membership)
        modelBuilder.Entity<TenantUser>(entity =>
        {
            entity.ToTable("tenant_users", schema);
            entity.HasKey(e => new { e.TenantId, e.UserId });

            entity.Property(e => e.Status).HasMaxLength(50).IsRequired();

            entity.HasOne(e => e.Tenant)
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Map Role
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();

            entity.HasOne(e => e.Tenant)
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.Name, e.TenantId }).IsUnique();
        });

        // Map Invitation
        modelBuilder.Entity<Invitation>(entity =>
        {
            entity.ToTable("invitations", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Email).HasMaxLength(150).IsRequired();
            entity.Property(e => e.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(e => e.TokenHash).IsUnique();
            entity.HasIndex(e => new { e.TenantId, e.Email })
                .IsUnique()
                .HasFilter("\"AcceptedAt\" IS NULL AND \"RevokedAt\" IS NULL");
            entity.Ignore(e => e.IsUsable);
            entity.OwnsMany(e => e.Assignments, assignment => assignment.ToJson());

            entity.HasOne<Tenant>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        });

        // Map Permission
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("permissions", schema);
            entity.HasKey(e => e.Code);
            entity.Property(e => e.Code).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(250).IsRequired();
        });

        // Map RolePermission (Join table)
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("role_permissions", schema);
            entity.HasKey(e => new { e.RoleId, e.PermissionCode });

            entity.HasOne(e => e.Role)
                .WithMany()
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Permission)
                .WithMany()
                .HasForeignKey(e => e.PermissionCode)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Map UserRole
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();

            // A null company means tenant-wide, and a null branch means company-wide; duplicates must still be rejected.
            entity.HasIndex(e => new { e.UserId, e.RoleId, e.TenantId, e.CompanyId, e.BranchId })
                .IsUnique()
                .AreNullsDistinct(false);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Explicitly ignore Role/Tenant cascade deletions in UserRole or let EF handle it
            entity.HasOne(e => e.Role)
                .WithMany()
                .HasForeignKey(e => e.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Tenant)
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Map UserPreference
        modelBuilder.Entity<UserPreference>(entity =>
        {
            entity.ToTable("user_preferences", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Key).HasMaxLength(UserPreference.MaxKeyLength).IsRequired();
            entity.Property(e => e.Value).HasColumnType("jsonb").IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            // A null company means a tenant-wide user preference, and that key must be unique too.
            entity.HasIndex(e => new { e.TenantId, e.UserId, e.CompanyId, e.Key })
                .IsUnique()
                .AreNullsDistinct(false);

            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Map RefreshToken
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.FamilyId).IsRequired();
            entity.Property(e => e.TokenHash).HasMaxLength(RefreshToken.MaxTokenHashLength).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.ExpiresAt).IsRequired();
            entity.Property(e => e.RevokedAt).IsConcurrencyToken();
            entity.Property(e => e.RevokedReason).HasMaxLength(RefreshToken.MaxRevokedReasonLength);
            entity.Property(e => e.CreatedByIp).HasMaxLength(RefreshToken.MaxIpAddressLength);
            entity.Property(e => e.LastUsedByIp).HasMaxLength(RefreshToken.MaxIpAddressLength);
            entity.Property(e => e.DeviceName).HasMaxLength(RefreshToken.MaxDeviceNameLength);
            entity.Property(e => e.UserAgent).HasMaxLength(RefreshToken.MaxUserAgentLength);

            entity.Ignore(e => e.IsExpired);
            entity.Ignore(e => e.IsRevoked);
            entity.Ignore(e => e.IsActive);

            entity.HasIndex(e => e.TokenHash).IsUnique();
            entity.HasIndex(e => e.FamilyId);
            entity.HasIndex(e => new { e.UserId, e.RevokedAt, e.ExpiresAt });

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Map UserLoginHistory
        modelBuilder.Entity<UserLoginHistory>(entity =>
        {
            entity.ToTable("user_login_histories", schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Email).HasMaxLength(UserLoginHistory.MaxEmailLength).IsRequired();
            entity.Property(e => e.IsSuccess).IsRequired();
            entity.Property(e => e.FailureReason).HasMaxLength(UserLoginHistory.MaxFailureReasonLength);
            entity.Property(e => e.OccurredAt).IsRequired();
            entity.Property(e => e.IpAddress).HasMaxLength(UserLoginHistory.MaxIpAddressLength);
            entity.Property(e => e.DeviceName).HasMaxLength(UserLoginHistory.MaxDeviceNameLength);
            entity.Property(e => e.UserAgent).HasMaxLength(UserLoginHistory.MaxUserAgentLength);

            entity.HasIndex(e => new { e.UserId, e.OccurredAt });
            entity.HasIndex(e => new { e.Email, e.OccurredAt });

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.ApplyIdentityDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
