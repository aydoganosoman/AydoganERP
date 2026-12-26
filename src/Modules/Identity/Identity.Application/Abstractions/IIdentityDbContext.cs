using System.Data.Common;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Identity.Application.Abstractions;

public interface IIdentityDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<User> Users { get; }
    DbSet<TenantUser> TenantUsers { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<Invitation> Invitations { get; }
    DbSet<UserPreference> UserPreferences { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<UserLoginHistory> UserLoginHistories { get; }
    DatabaseFacade Database { get; }
    DbTransaction? CurrentDbTransaction { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs work in one transaction while holding the tenant's access lock, so concurrent changes
    /// cannot, for example, each remove a different last administrator.
    /// </summary>
    Task RunExclusiveAsync(Guid tenantId, Func<Task> work, CancellationToken cancellationToken);
}
