namespace BuildingBlocks.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string Ip { get; }
    string UserEmail { get; }
    Guid? UserId { get; }
    bool IsSuperAdmin { get; }
    IReadOnlySet<string> Permissions { get; }

    /// <summary>Permissions granted by tenant-wide roles, independent of the active company.</summary>
    IReadOnlySet<string> TenantPermissions { get; }
}

public static class CurrentUserServiceExtensions
{
    /// <summary>True when the user may act on the whole tenant, not only the company in their token.</summary>
    public static bool HasTenantPermission(this ICurrentUserService user, string permission) =>
        user.IsSuperAdmin || user.TenantPermissions.Contains(permission);
}
